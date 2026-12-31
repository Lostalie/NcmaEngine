using Ncma.Editor.Services;
using Ncma.Export;
using Ncma.Gui;

namespace Ncma.Editor.App;

internal sealed unsafe partial class EditorPresenter
{
    private SolverPackaging _solverPackaging;
    private string _kitPath = Path.Combine(AppContext.BaseDirectory, "tools", "game-sdk");
    private string _packFeed = "";
    private GameBuildOperation? _buildingGame;
    private Task<AndroidPackage>? _buildingAndroid;
    private Task<MiniGamePackage>? _buildingMiniGame;
    private GameInstallReview? _installReview;
    private GamePreviewReview? _levelReview;
    private Task<ExportLaunch>? _trialGame;
    private ExportRecovery? _gameRecovery;
    private ExportReceipt? _gameResult;
    private GamePluginEvidence? _gameEvidence;
    private Task<ExportReceipt>? _publishingGame;
    private CancellationTokenSource? _gameCancel;
    private Task<GameArchive>? _zipping;
    private GameArchive? _archive;
    private string _releaseNote = "";
    private bool GameBusy => _buildingMiniGame != null || _buildingAndroid != null || _trialGame != null || _buildingGame != null || _publishingGame != null || _zipping != null;

    private void StopGameExport()
    {
        _buildingGame?.Cancel();
        _gameCancel?.Cancel();
    }

    internal void DrainGameExport()
    {
        StopGameExport();
        while (GameBusy)
        {
            PollGameExport();
            if (GameBusy) Thread.Sleep(40);
        }
    }

    private void ResetGameReview()
    {
        if (GameBusy) throw new InvalidOperationException("export_busy");
        _installReview = null;
        _levelReview = null;
        _gameRecovery = null;
        _gameResult = null;
        _archive = null;
        _releaseNote = "";
    }

    private void PollGameExport()
    {
        if (!GameBusy) return;
        if (_buildingMiniGame?.IsCompleted == false || _buildingAndroid?.IsCompleted == false ||
            _buildingGame?.Result.IsCompleted == false || _publishingGame?.IsCompleted == false ||
            _trialGame?.IsCompleted == false || _zipping?.IsCompleted == false) return;
        try
        {
            _releaseNote = "";
            if (_buildingMiniGame != null)
            {
                var package=_buildingMiniGame.GetAwaiter().GetResult();
                _miniNotice=$"已核验 {string.Join("、",package.Platforms)} · 共 {package.Bytes / 1048576.0:F1} MiB · {package.Path}";
            }
            else if (_buildingAndroid != null)
            {
                var package=_buildingAndroid.GetAwaiter().GetResult();
                _androidNotice=$"已生成测试 APK · {package.Bytes / 1048576.0:F1} MiB · {package.Path} · SHA-256 {package.Sha256}";
            }
            else if (_trialGame != null)
            {
                var play = _trialGame.GetAwaiter().GetResult();
                _previousTrial = play;
                _trialHistorical = false;
                _releaseNote = play.Passed ? $"试跑结束 · {play.Ticks} 步 / {play.Frames} 帧 · 编辑文档未写回" :
                    "试跑结束 · " + play.Reason;
            }
            else if (_zipping is not null) _archive = _zipping.GetAwaiter().GetResult();
            else
            {
                _gameResult = (_publishingGame ?? _buildingGame!.Result).GetAwaiter().GetResult();
                if (_buildingGame is not null && _gameResult.Step == ExportStep.Staged)
                {
                    _gameEvidence = _export!.DescribeBuild(_gameResult);
                    _pluginSession?.TryObserveExport(_gameEvidence);
                }
            }
        }
        catch (OperationCanceledException) when (_buildingMiniGame != null)
        {
            _miniNotice="已取消小游戏构建。重新预检后可再次构建。";
        }
        catch (OperationCanceledException) when (_buildingAndroid != null)
        {
            _androidNotice="已取消 APK 构建。重新预检后可再次构建。";
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            _exportIssue = BoundMessage(e.Message, 480);
        }
        finally
        {
            _trialGame = null;
            _buildingAndroid = null;
            _buildingMiniGame = null;
            _buildingGame = null;
            _publishingGame = null;
            _zipping = null;
            _gameCancel?.Dispose();
            _gameCancel = null;
            _generation = checked(_generation + 1);
        }
    }

    private object? GameIntent(string name) => name switch
    {
        "prepare" => _export?.DependenciesReview,
        "compile" => _buildingGame?.Waiting,
        "review" or "zip" or "levels" => _gameResult,
        "trial" => _levelReview,
        "launch" => _installReview,
        "restore" => _gameRecovery,
        "cancel" => (object?)_buildingMiniGame ?? (object?)_buildingAndroid ?? (object?)_trialGame ?? (object?)_buildingGame ?? (object?)_publishingGame ?? _zipping,
        _ => _exportOptions
    };

    private void ReleaseIntent(string name, string text, object? captured)
    {
        if (captured == null || !ReferenceEquals(captured, GameIntent(name))) return;
        if (GameBusy && name is not ("compile" or "cancel")) return;
        var service = _export!;
        if (_authoring != null && name is "tools" or "prepare" or "compile" or "review" or "launch" or "restore" or "levels" or "trial")
            RequireSaved();
        switch (name)
        {
            case "sdk":
            case "feed":
                if (System.Text.Encoding.UTF8.GetByteCount(text) > 1000 || text.Any(char.IsControl)) throw new ArgumentException("export_path_budget");
                if (name == "sdk") _kitPath = text; else _packFeed = text;
                ClearExport();
                _exportOptions = _exportOptions! with { };
                break;
            case "solver":
                _solverPackaging = _solverPackaging == SolverPackaging.Shared ? SolverPackaging.SelectedOnly : SolverPackaging.Shared;
                ClearExport();
                _exportOptions = _exportOptions! with { };
                break;
            case "tools":
                var review = service.ReviewOffline(new(_kitPath, _packFeed == "" ? null : _packFeed, _solverPackaging));
                _exportLines = DescribePlan(review.Plan).Select(line => BoundMessage(line, 512)).ToArray();
                _exportPage = 0;
                break;
            case "prepare":
                _buildingGame = service.PrepareOffline((GameDependencyReview)captured);
                break;
            case "compile":
                _buildingGame!.ApproveBuild((GameBuildReview)captured);
                break;
            case "cancel":
                StopGameExport();
                _releaseNote = "已请求取消，正在等待当前任务退出。";
                break;
            case "levels":
                _installReview = null;
                _levelReview = service.ReviewLevels((ExportReceipt)captured);
                break;
            case "trial":
                _gameCancel = new();
                _trialGame = service.PlayLevels((GamePreviewReview)captured, _gameCancel.Token);
                _levelReview = null;
                break;
            case "review":
                _levelReview = null;
                _installReview = service.ReviewInstall((ExportReceipt)captured);
                break;
            case "launch":
                _gameCancel = new();
                _publishingGame = service.InstallAndVerify((GameInstallReview)captured, _gameCancel.Token);
                _installReview = null;
                break;
            case "zip":
                _gameCancel = new();
                _zipping = service.Archive((ExportReceipt)captured, _gameCancel.Token);
                _archive = null;
                break;
            case "audit":
                ClearExport();
                _gameRecovery = service.ReviewRecovery(_exportOptions!.OutputDirectory);
                if (_gameRecovery == null) _releaseNote = "未发现当前项目待恢复的切换记录。";
                break;
            case "restore":
                _publishingGame = service.RestorePrevious((ExportRecovery)captured);
                _gameRecovery = null;
                break;
        }
    }

    private void GameReleasePanel(ref ulong label)
    {
        void Command(ulong key, string title, string action, bool enabled = true, bool primary = false) =>
            AddStyled(GuiItemKind.Button, 88, key, title, new("extensions_export_release_" + action, Operation: GameIntent(action)),
                enabled: enabled, visual: primary ? Visual.Primary : Visual.Default);
        if (_releaseNote != "") Note(ref label, _releaseNote);
        if (GameBusy)
        {
            Note(ref label, _buildingGame?.Phase switch
            {
                "offline-restore" => "正在用离线缓存准备依赖…",
                "await-compile" => "准备就绪 · 仅在确认后编译、烘焙并发布到暂存区",
                "compile" => "正在编译已审阅的 C# 脚本…",
                "cook" => "正在烘焙场景和资源…",
                "publish" => "正在构建 Windows 游戏包…",
                "verify" => "正在核验文件与依赖…",
                _ => _buildingMiniGame != null ? "正在离线编译 C# WASM、生成小游戏分包并核验工程…" :
                    _buildingAndroid != null ? "正在编译 Android 游戏、生成测试签名并核验 APK…" :
                    _trialGame != null ? "独立 Player 试跑中 · 在游戏窗口中操作，关闭窗口后返回编辑。" :
                    _zipping != null ? "正在压缩并解压复验…" :
                    _publishingGame != null ? "正在核对并切换，请等待游戏窗口正常关闭…" : "正在核验工具链…"
            }, Visual.Heading);
            if (_buildingGame?.Waiting is { } ready)
            {
                Note(ref label, "准备摘要   " + ready.Preparation);
                Note(ref label, "工作目录   " + BoundMessage(ready.WorkingDirectory, 360));
                Command(22, "批准本次编译与构建 · 60 秒内有效", "compile", primary: true);
            }
            if (_gameCancel != null || _buildingGame != null) Command(23, "取消并等待退出", "cancel");
            return;
        }

        if (_gameRecovery != null)
        {
            Note(ref label, "恢复检查   " + _gameRecovery.Finding, Visual.Warning);
            Note(ref label, "记录   " + _gameRecovery.Last.Folder);
            Note(ref label, "上个版本   " + (_gameRecovery.Last.Target.OldIdentity ?? "无"));
            if (_gameRecovery.RestoreApproval != null) Command(28, "确认恢复上一版本", "restore");
        }
        if (_gameResult is { } product)
        {
            Note(ref label, $"发布状态   {product.Step}    {product.Diagnostic}", Visual.Heading);
            Note(ref label, "记录   " + BoundMessage(product.Folder, 360));
            if (product.Artifact is { } built)
            {
                Note(ref label, $"成品   {built.Size:N0} B · {built.Files} 文件 · 缓存命中 {built.CacheHits} / {built.CacheHits + built.CacheMisses}");
                Note(ref label, "包摘要   " + built.Identity);
            }
            if (product.Step == ExportStep.Staged)
            {
                Note(ref label, "构建仅生成候选包，尚未切换。");
                Command(31, "在目标后端试跑", "levels");
                    if (_levelReview != null)
                    {
                        Note(ref label, "试跑执行此包的游戏脚本，使用独立进度和设置。关闭游戏后原场景与选择保持不变。", Visual.Warning);
                        Note(ref label, "试跑摘要   " + _levelReview.Approval);
                        Command(32, "确认试跑候选包 · 60 秒内有效", "trial", primary:true);
                    }
                Command(13, "审阅切换与启动验证", "review");
                if (_installReview is not null)
                {
                    Note(ref label, "将启动候选游戏、正常关闭、备份并替换目标，然后再次启动验证。游戏脚本会实际执行。", Visual.Warning);
                    Note(ref label, "目标   " + BoundMessage(product.Target.Destination, 400));
                    Note(ref label, "旧包   " + (product.Target.OldIdentity ?? "首次安装 · 无旧版本"));
                    Command(24, "确认切换及两次启动 · 60 秒内有效", "launch", primary: true);
                }
            }
            if (product.Step == ExportStep.Completed)
            {
                if (product.InstalledRun?.Graphics is { } actual)
                    Note(ref label, $"游戏请求 {actual.Requested}    实际 {actual.Actual} {actual.ApiVersion}    {actual.Adapter}");
                Note(ref label, $"目标启动   {product.InstalledRun!.Frames} 帧 / {product.InstalledRun.Ticks} Tick");
                if (product.Target.OldIdentity != null) Note(ref label, "备份   " + BoundMessage(product.Backup, 360));
            }
            if (product.Step is ExportStep.Staged or ExportStep.Completed) Command(25, "生成 ZIP 并解压核验", "zip");
            if (_archive != null)
            {
                Note(ref label, $"ZIP   {_archive.Bytes:N0} B   " + BoundMessage(_archive.Zip, 360));
                Note(ref label, "ZIP 摘要   " + _archive.Sha256);
            }
        }
        if (_export!.Plan is { CanBuild: true })
        {
            Command(12, "审阅发布工具与离线依赖", "tools", primary: true);
            if (_export.DependenciesReview is { } request)
            {
                var tools = request.Tools;
                Note(ref label, $".NET SDK {tools.Sdk}   ·   引用包 {tools.Net8}   ·   离线包 {tools.Packages.Length}");
                Note(ref label, $"{request.Plan.TargetRecipe}    ·    图形文件 {request.Graphics.Files.Length} 项，详见预检清单");
                Note(ref label, "游戏 SDK    " + tools.KitSha256);
                Note(ref label, $"物理库  {tools.Solvers.Source ?? "无"}  ·  需要 {tools.Solvers.Requested} / 编译 {tools.Solvers.Binary}");
                if (tools.Solvers.Reason != null) Note(ref label, "未选求解器仍随共享库入包  " + tools.Solvers.Reason, Visual.Warning);
                foreach (var pack in tools.Packages) Note(ref label, pack.Path + "   " + pack.Sha256);
                Note(ref label, "只允许可信 SDK 和本地依赖。在新工作目录生成输入并还原，不执行游戏。", Visual.Warning);
                Command(21, "批准离线准备 · 60 秒内有效", "prepare");
            }
        }
        if (_exportOptions!.OutputDirectory.Length > 0) Command(27, "检查中断与恢复", "audit");
    }
}
