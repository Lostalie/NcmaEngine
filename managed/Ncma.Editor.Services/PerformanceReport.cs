using System.Globalization;
using System.Text;
using System.Text.Json;
using Ncma.Application;
using Ncma.Rendering;

namespace Ncma.Editor.Services;

public sealed partial class PerformanceTrace
{
    // An explicit zero section keeps a sub-microsecond negative delta from appearing as -0 ms.
    private static string N(double? ms) => ms?.ToString("0.###;-0.###;0", CultureInfo.InvariantCulture) ?? "未知";
    private static string Stats(string name, IntervalSummary s) =>
        $"{name} · {s.Count} 样本  p50 {N(s.P50)}  p95 {N(s.P95)}  p99 {N(s.P99)}  最大 {N(s.Max)} ms" +
        (s.Exceeded.HasValue ? $"  超 {N(s.Budget)} ms 共 {s.Exceeded} 次，最长连续 {s.LongestStreak}" : "");
    private static string Marker(TraceEvent flag) => flag switch
    {
        TraceEvent.Start => "开始", TraceEvent.Checkpoint => "写入检查点", TraceEvent.Defeat => "失败",
        TraceEvent.Retry => "重试完成", TraceEvent.Hit => "有效命中", TraceEvent.Enter => "进入关卡",
        TraceEvent.Return => "返回标题", TraceEvent.Complete => "通关", TraceEvent.Pause => "暂停",
        TraceEvent.Resume => "恢复", TraceEvent.SaveFailed => "存档失败", TraceEvent.TransitionFailed => "换关失败",
        TraceEvent.DeviceRecovery => "设备重建", TraceEvent.Continue => "继续", TraceEvent.Restore => "恢复存档",
        TraceEvent.ViewChanged => "视口变化", _ => ""
    };
    private static string EventNames(TraceEvent events) => string.Join(" · ",
        Enum.GetValues<TraceEvent>().Where(flag => (flag & events) != 0).Select(Marker));

    public string[] Overview()
    {
        var h = Header;
        var t = Footer;
        List<string> lines =
        [
            $"{Route ?? "自由运行"}  {h.Mode}  {h.Width} × {h.Height}  DPI ×{h.Dpi:G4}  {h.Quality}",
            $"{h.Build}  {h.Runtime}  {h.Platform}",
            $"{h.Cpu}  {h.Adapter ?? "无设备信息"}  驱动 {h.Driver ?? "未知"}",
            $"采集 {Run:N}  {h.Renderer}  验证层 {h.DebugLayer?.ToString() ?? "未知"}  垂直同步 {h.VSync?.ToString() ?? "未知"}",
            $"限帧 {h.FrameLimit?.ToString() ?? "无"}  固定步 {N(h.FixedDelta * 1000)} ms  帧预算 {N(h.BudgetMs)} ms",
            $"启动 {N(StartupMs)} ms  退出 {N(ShutdownMs)} ms  退出码 {t.ExitCode}  已清理 {t.ShutdownClean}",
            $"产生 {t.Produced}  写出 {t.Written}  队列丢弃 {t.QueueDrops}  预算丢弃 {t.BudgetDrops}  {(Complete ? "完整" : "不可用于性能结论")}",
            Stats("全部循环", Loops), Stats("正常游玩", Gameplay), Stats("切换与存档", Transitions),
            Stats("Present 返回间隔", Returns),
            $"主线程记录 {N(Milliseconds(t.ObservationTicks))} ms / {t.ObservationAllocated} B，含入队 {N(Milliseconds(t.ProducerTicks))} ms",
            $"后台序列化和写入 {N(Milliseconds(t.WriterTicks))} ms / {t.WriterAllocated} B。计时含观测开销。",
            $"记录缓冲 {(h.ReusesBuffer ? "复用" : "逐帧分配")}  首帧后 {Math.Max(0, Count - 1)} 帧写出 {N(Milliseconds(t.SteadyWriterTicks))} ms / {t.SteadyWriterAllocated} B",
            "GPU 各域可能重叠。帧级查询覆盖视图准备到 Present 前，不含显示等待及更早的离屏工作。"
        ];
        foreach (var g in Gpu)
        {
            lines.Add(Stats(g.Lane.ToString(), Lane(g.Lane)));
            lines.Add($"  有效 {g.Valid}/{g.Expected}  延迟 {g.Late}  待返回 {g.Pending}  不连续 {g.Disjoint}  无效 {g.Invalid}  失败 {g.Failed}  未知 {g.Unknown}");
            lines.Add($"  跳过 {g.Skipped}  重复读取 {g.RepeatedReads}  找不到来源帧 {g.MissingOrigin}");
        }
        lines.Add($"项目 {h.Project:N} / {h.Profile}  工具 {h.Toolchain ?? "未知"}");
        lines.Add($"构建计划 {h.Plan ?? "未知"}");
        lines.Add($"成品 {h.Product ?? "未知"}");
        lines.Add($"输入 {h.ReplayHash ?? "未绑定"}");
        lines.Add($"事件 {t.EventDigest ?? "未绑定"}");
        lines.Add($"记录 SHA-256 {Sha256}");
        return lines.ToArray();
    }

    public string Caption(int index)
    {
        ref readonly var f = ref Frames[index];
        string progress = f.State.Checkpoint == null ? "" : $" / {f.State.Checkpoint}";
        return $"#{f.Loop.Sequence}  {f.SourceLevel}.{f.SourceGeneration}  步 {f.TickBefore} → {f.TickAfter}  " +
            $"{N(Wall(f))} ms  {EventNames(f.Events)}{progress}";
    }

    public string[] Detail(int index)
    {
        var f = Frames[index];
        var l = f.Loop;
        var phase = l.Phases;
        string T(long? t) => t is long ticks ? N(Milliseconds(ticks)) : "—";
        List<string> lines = [];
        for (int i = Math.Max(0, index - 2); i <= Math.Min(Count - 1, index + 2); i++)
        {
            var loop = Frames[i].Loop.Sequence;
            var prior = i > 0 ? Frames[i - 1].Loop.Sequence : 0;
            if (loop != prior + 1) lines.Add($"记录缺口 #{prior + 1} 至 #{loop - 1}");
            lines.Add((i == index ? "当前  " : "        ") + Caption(i));
        }
        if (index == Count - 1 && Footer.Produced > l.Sequence) lines.Add($"尾部缺口 {Footer.Produced - l.Sequence} 次");
        lines.Add($"结果 {l.Outcome}  {f.State.Level}.{f.State.Generation}  修订 {f.State.Revision}  写盘 {f.State.Writes}  生命 {f.State.Health?.ToString("G5") ?? "—"}");
        lines.Add($"命中 {f.State.Hits}  请求音效 {f.State.Impacts}  播放 {f.State.Cues}  丢弃 {f.State.Drops}  通关 {f.State.Complete}");
        lines.Add($"会话 {f.Session:N}  世界 {f.World:N}");
        lines.Add($"暂停 {f.Paused}  失焦 {f.Unfocused}  无可用表面 {f.NoSurface}  读回 {f.Readback}  {f.Width} × {f.Height}  DPI ×{f.Dpi}");
        lines.Add($"CPU 墙钟 {N(Wall(f))} ms  分配 {l.OwnerAllocatedBytes} B  Present 返回间隔 {T(l.PresentReturnIntervalTicks)} ms");
        lines.Add($"控制 {T(phase.Control)}（含切换和存档 {T(f.TransitionTicks)}）  平台 {T(phase.Platform)}  输入 {T(phase.Input)}  限帧 {T(phase.Pacing)} ms");
        lines.Add($"模拟 {T(phase.Simulation)}  呈现 {T(phase.Presentation)}  恢复 {T(phase.Recovery)} ms");
        void ShowWrites(string label, RecordWrites? record)
        {
            if (record is not { } w) return;
            lines.Add($"{label}成功 {w.Saved}/{w.Attempts}  尝试 {w.EncodedBytes} B  共 {T(w.Total)} ms（计入所在阶段）");
            lines.Add($"  强制刷新 {T(w.Flush)}  替换和解锁 {T(w.Publish)}  其余准备、写入与复核 {T(w.Total-w.Flush-w.Publish)} ms");
        }
        ShowWrites("设置写入", f.Preferences);
        ShowWrites("进度写入", f.Progress);
        if (f.Release is { } level)
        {
            lines.Add($"请求 {level.Request} → {level.Target}  准备资源 {T(level.Load)}  视图 {T(level.PrepareView)}  启动 {T(level.Start)}  切换 {T(level.Switch)} ms");
            lines.Add($"释放{(level.Previous ? "旧关卡" : "未发布候选")} {level.Level}.{level.Generation}  第 {level.Attempt} 次 {T(level.Close)} ms");
            lines.Add($"  原持有 {level.Held}  尚未关闭 {level.Remaining}  关闭前声音 {level.Voices?.ToString() ?? "—"}  平面刚体 {level.PlaneBodies?.ToString() ?? "—"}  缓存项 {level.CacheEntries?.ToString() ?? "—"}");
        }
        if (f.Simulation is { } sim)
        {
            var a = sim.Advance;
            lines.Add($"推进 {a.AdvanceSequence} / {a.Kind}  {N(a.CpuWallMilliseconds)} ms  {a.OwnerThreadAllocatedBytes} B  提交 {a.CommittedSteps} 步  Update {a.IncludesUpdate}");
            if (!StepsCovered(f)) lines.Add("部分固定步明细缺失");
            foreach (var step in f.Steps)
            {
                lines.Add($"步 {step.Attempt} {(step.Committed ? "已提交" : "未提交")}  +{T(step.Start - l.StartedTimestamp)} 至 +{T(step.End - l.StartedTimestamp)} ms");
                lines.Add($"  准备 {T(step.Setup)}  脚本与调度 {T(step.Callbacks)}  输入 {T(step.Input)}  预检 {T(step.Preflight)}  联合计算 {T(step.Coupled)} ms");
                long? own = step.Prepare - step.Metadata - step.Instances - step.Receipts - step.Render;
                lines.Add($"  线程 {step.Owner}  提交准备 {T(step.Prepare)}  其中自身 {T(own)}  元数据 {T(step.Metadata)}  实例 {T(step.Instances)}  回执 {T(step.Receipts)}  绘制 {T(step.Render)} ms");
                if (step.Schedule is { } schedule)
                {
                    lines.Add($"  调度 {schedule.Graph}  略去 {schedule.Omitted} 项。起止时间相对本帧，线程可重叠。");
                    foreach (var job in schedule.Tasks)
                    {
                        lines.Add($"  {job.Id}  {job.State}  线程 {job.Thread?.ToString() ?? "未知"}  " +
                            $"+{T(job.Start - l.StartedTimestamp)} 至 +{T(job.Start + job.Duration - l.StartedTimestamp)} ms  " +
                            $"分配 {job.Allocated?.ToString() ?? "未知"} B  预算计费 {job.BudgetBytes?.ToString() ?? "未知"} B");
                    }
                }
                lines.Add($"  安装 {T(step.Install)}  提交观察 {T(step.Observer)} ms");
            }
            void Batch(string name, Ncma.Physics.PhysicsBatchTiming b)
            {
                lines.Add($"  {name} 第 {b.Sequence} 步  刚体 {b.Bodies}  角色 {b.Characters}  速度输入 {b.VelocityInputs}  接触 {b.Contacts}");
                lines.Add($"  批次增量 {b.Batches}  接口计数复制 {b.CopiedBytes} B  准备 {T(b.Preparation)}  单独上传 {T(b.Upload)} ms");
                lines.Add($"  接口 {T(b.Invoke)}  独立读回 {T(b.ReadStates)}  结果处理 {T(b.Publish)} ms  内核计时 {N(b.NativeMilliseconds)} ms");
            }
            if (f.Characters is { Length: > 0 } || f.Planes is { Length: > 0 })
                lines.Add("物理批处理按已提交步排列。内核时间包含在接口调用内，角色步合并输入、计算与状态返回。— 表示没有单独计时。");
            foreach (var x in f.Characters ?? [])
            {
                var actor = x.Character;
                lines.Add($"角色步 {actor.Tick}  准备 {N(actor.PreparationMilliseconds)}  动作 {N(actor.ActionMilliseconds)}  根运动 {N(actor.RootMilliseconds)} ms");
                lines.Add($"  战斗 {N(actor.CombatMilliseconds)}  查询 {N(actor.QueryMilliseconds)}  提交 {N(actor.CommitObserverMilliseconds)} ms（区间可能嵌套）");
                Batch("Jolt", x.Movement);
            }
            foreach (var plane in f.Planes ?? []) Batch("Box2D", plane);
            if (f.Characters == null && sim.LastCharacterStep is { } c)
            {
                lines.Add($"角色步 {c.Tick}  准备 {N(c.PreparationMilliseconds)}  动作 {N(c.ActionMilliseconds)}  根运动 {N(c.RootMilliseconds)} ms");
                lines.Add($"  战斗 {N(c.CombatMilliseconds)}  查询 {N(c.QueryMilliseconds)}  提交 {N(c.CommitObserverMilliseconds)} ms（区间可能嵌套）");
                lines.Add($"  {c.Native.Dimension}  物理 {N(c.Native.LastStepMilliseconds)} ms  活动刚体 {c.Native.LiveBodies}  累计批次 {c.Native.Batches} / {c.Native.CopiedBytes} B");
            }
        }
        lines.Add($"求解器允许 / 已观察激活 {f.State.AllowedSolvers}/{f.State.ActiveSolvers}  Box2D 刚体 {f.State.Bodies}  步 {f.State.PlaneSteps}");
        if (f.Presentation is { } p)
        {
            lines.Add($"渲染代次 {p.Generation}  渲染帧 {p.HostFrame}  呈现调用 {N(p.CpuWallMilliseconds)} ms / {p.OwnerThreadAllocatedBytes} B");
            if (p.Counters is { } u)
            {
                lines.Add($"主提交 {u.MainSubmissions}  蒙皮批次 {u.SkinBatches}  UI 绘制 {u.UiDrawSubmissions}  离屏生成 {u.UiProductions}");
                lines.Add($"上传 B  网格 {u.MeshUploadedBytes}  资源 {u.ResourceUploadedBytes}  环境 {u.EnvironmentUploadedBytes}  调色板 {u.PaletteBytes}  UI {u.UiUploadedBytes}");
                lines.Add($"复制 B  场景 {u.SceneCopiedBytes}  常量 {u.SceneConstantBytes}  后处理 {u.PostConstantBytes}");
            }
            if (f.View?.Scene is { } draw)
            {
                lines.Add($"场景提取 {N(draw.Cpu.ExtractionMilliseconds)} ms  编码 {N(draw.Cpu.EncodeMilliseconds)} ms  几何 / 阴影 {draw.Cpu.GeometryDraws}/{draw.Cpu.ShadowDraws}");
                if (draw.Animation is { } a)
                {
                    lines.Add($"动画  角色 {a.Characters}  骨骼 {a.Bones}  调色板 {a.PaletteEntries}  姿态代次 {a.PoseGeneration}");
                    lines.Add($"采样 {N(a.SampleMilliseconds)}  调色板 {N(a.PaletteMilliseconds)}  蒙皮提交 {N(draw.SkinSubmissionMilliseconds)} ms（CPU 端）");
                }
            }
            if (f.View?.Ui is { } ui)
                lines.Add($"UI {ui:N}  呈现修订 {f.View.UiRevision}  布局累计 {f.View.LayoutPasses} 次");
            foreach (var lane in Enum.GetValues<ProfileLane>())
            {
                if (!gpu.TryGetValue((index, lane), out var q)) { lines.Add($"{lane}  {(Expected(f, lane) ? "未知" : "未发生")}"); continue; }
                string time = q.State == GpuSampleState.Valid ? $"{N(q.Ms)} ms" : $"{q.State} · 未知";
                lines.Add($"{lane}  {time}  序号 {q.Sequence}  来源渲染帧 {q.Origin}  读取循环 #{q.ReadAt}  修订 {q.Revision}");
            }
        }
        else lines.Add("无对应呈现样本");
        return lines.ToArray();
    }

    public int ResourceAnchor(int index)
    {
        if ((uint)index >= Count) throw new ArgumentOutOfRangeException(nameof(index));
        while (index >= 0 && Frames[index].Memory == null) --index;
        return index;
    }
    public string[] ResourcesAt(int index, int? baseline = null)
    {
        int anchor = ResourceAnchor(index);
        if (baseline >= anchor) baseline = null;
        var m = anchor < 0 ? Header.Ready : Frames[anchor].Memory;
        if (m == null) return ["未采集资源快照"];
        static string V(long? value) => value >= 0 ? value.Value.ToString() : "未知";
        List<string> lines =
        [
            anchor < 0 ? "启动完成快照" : $"来自循环 #{Frames[anchor].Loop.Sequence} · {Frames[anchor].State.Level}.{Frames[anchor].State.Generation} · 已观察资源 {m.Assets.Length} · 略去 {m.OmittedAssets}",
            $"进程私有 {V(m.PrivateBytes)} B  工作集 {V(m.WorkingSet)} B  句柄 {V(m.Handles)}",
            $"托管堆 {m.Managed} B  进程累计分配约 {m.Allocated} B  GC {m.Gen0}/{m.Gen1}/{m.Gen2}",
            $"最近一次 GC 的提交内存 {V(m.GcCommitted)} B  碎片 {V(m.GcFragmented)} B  程序集 {V(m.Assemblies)}  加载上下文 {V(m.Contexts)}",
            $"缓存代次 {m.CacheGeneration}  复用 {V((long?)m.CacheReuses)}  活动声音 {V(m.Voices)}  共享音频样本 {V(m.CueBytes)} B",
            "物理显存未知。各域逻辑字节有重叠，不汇总。上传按帧计，缓存按快照计。"
        ];
        AddSubmission(lines, index, m);
        if (!m.Available) lines.Add("部分资源未能采集");
        if (m.Ledger is { } ledger)
        {
            lines.Add($"设备 {ledger.Generation}  失效 {ledger.Failed}  帧内 {ledger.ActiveFrame}");
            foreach (var d in ledger.Domains) lines.Add($"  {d.Domain}  {d.LiveResources} 项 / {d.LogicalBytes} B");
        }
        if (anchor != index) lines.Add("该帧没有独立快照，已标明最近的观测点。");
        if (anchor >= 0)
        {
            int prior = baseline ?? (anchor - 1);
            if (!baseline.HasValue) while (prior >= 0 && Frames[prior].Memory == null) --prior;
            if (prior >= 0 && prior < anchor && Frames[prior].Memory != null)
            {
                var diff = CompareResources(prior, anchor);
                lines.Add($"#{diff.Before} → #{diff.After}  同一状态 {diff.SameState}  同一设备 {diff.SameDevice}  资产清单完整 {diff.FullInventory}");
                lines.Add($"私有字节差 {diff.PrivateBytes?.ToString() ?? "未知"}  进程累计分配差 {diff.Allocated} B  句柄差 {diff.Handles?.ToString() ?? "未知"}");
                foreach (var d in diff.Domains.Where(d => d.LiveResources != 0 || d.LogicalBytes != 0))
                    lines.Add($"  {d.Domain}  变化 {d.LiveResources:+#;-#;0} 项 / {d.LogicalBytes:+#;-#;0} B");
                foreach (var a in diff.Assets)
                {
                    lines.Add($"{a.Status}  {a.Owner}  {a.Bytes} B  引用 {a.References}  缓存 {a.Cache}  创建 / 最近取得 {a.Created}/{a.LastAcquired}");
                    lines.Add($"  {a.Asset:N}  版本 {a.Revision}  缓存指纹 {a.Hash[..16]}");
                }
                return lines.ToArray();
            }
        }
        foreach (var a in m.Assets) lines.Add($"RenderResourceCache/{a.Kind}  {a.Asset:N} v{a.Revision}  {a.Bytes} B  引用 {a.References}");
        return lines.ToArray();
    }

    public string[] CompareAt(PerformanceTrace other, int index)
    {
        var verdict = Compare(other);
        int j = Align(index, other);
        List<string> text =
        [
            verdict.Comparable ? "相同输入与结果，允许查看配对数据。单轮不判定改善。" : "仅展示差异 · " + string.Join(" / ", verdict.Differences),
            $"已对齐事件 {verdict.Aligned} 项",
            Stats("A 正常游玩", verdict.Baseline), Stats("B 正常游玩", verdict.Candidate)
        ];
        if (verdict.FirstDivergence is int first)
        {
            text.Add($"第 {first + 1} 个事件首次分歧");
            text.Add("A  " + (verdict.Left == null ? "缺少事件" : Caption(verdict.Left.Index)));
            text.Add("B  " + (verdict.Right == null ? "缺少事件" : other.Caption(verdict.Right.Index)));
        }
        text.Add("A  " + Caption(index));
        if (j < 0) { text.Add("B  无对应记录"); return text.ToArray(); }
        text.Add("B  " + other.Caption(j));
        var x = Frames[index];
        var y = other.Frames[j];
        text.Add($"修订 {x.State.Revision} → {y.State.Revision}  命中 {x.State.Hits} → {y.State.Hits}  音效请求 {x.State.Impacts} → {y.State.Impacts}");
        if (SameResult(x, y))
        {
            text.Add($"墙钟差 (B - A)  {N(other.Wall(y) - Wall(x))} ms  分配差 {y.Loop.OwnerAllocatedBytes - x.Loop.OwnerAllocatedBytes} B");
            foreach (var lane in Enum.GetValues<ProfileLane>())
            {
                double? a = gpu.TryGetValue((index, lane), out var q) && q.State == GpuSampleState.Valid ? q.Ms : null;
                double? b = other.gpu.TryGetValue((j, lane), out var r) && r.State == GpuSampleState.Valid ? r.Ms : null;
                text.Add($"{lane}  A {N(a)}  B {N(b)}  差 {N(b - a)} ms");
            }
        }
        text.AddRange(other.Detail(j));
        return text.ToArray();
    }

    public void Export(string file, int selected = 0, PerformanceTrace? candidate = null, int? baseline = null)
    {
        object Describe(PerformanceTrace trace) => new
        {
            trace.Run, trace.Sha256, trace.Route, trace.Complete, trace.Header, trace.Footer, trace.Loops, trace.Gameplay,
            trace.Returns, trace.Transitions, trace.Gpu, trace.Markers, trace.StartupMs, trace.ShutdownMs,
            lanes = Enum.GetValues<ProfileLane>().Select(l => new { lane = l.ToString(), times = trace.Lane(l) })
        };
        string[] detail = Count == 0 ? [] : Detail(selected);
        string[] resources = Count == 0 ? [] : ResourcesAt(selected, baseline);
        string[] comparison = candidate == null || Count == 0 ? [] : CompareAt(candidate, selected);
        OfflineDiagnosis.Write(file, new
        {
            format = "ncma.profile-review", version = 1, baseline = Describe(this),
            candidate = candidate == null ? null : Describe(candidate),
            comparison = candidate == null ? null : Compare(candidate), detail, resources,
            selection = Count == 0 ? null : new { index = selected, loop = Frames[selected].Loop.Sequence,
                frameView = Frames[selected].View, snapshot = ResourceAnchor(selected), comparedTo = baseline,
                characters = Frames[selected].Characters, planes = Frames[selected].Planes, release = Frames[selected].Release }
        }, "性能诊断", Overview().Concat(detail).Concat(resources)
            .Concat(candidate == null ? [] : new[] { "对照记录 B" }.Concat(candidate.Overview())).Concat(comparison)
            .Concat(markers.Select(m => Caption(m.Index))));
    }
}

internal static class OfflineDiagnosis
{
    internal static void Write<T>(string file, T model, string title, IEnumerable<string> lines)
    {
        if (!Path.IsPathFullyQualified(file) || file != Path.GetFullPath(file)) throw new InvalidDataException("diagnosis_path");
        GamePayload.DirectoryPath(Path.GetDirectoryName(file)!);
        GamePayload.RequireSegment(Path.GetFileName(file));
        byte[] data = Path.GetExtension(file).ToLowerInvariant() switch
        {
            ".json" => JsonSerializer.SerializeToUtf8Bytes(model, new JsonSerializerOptions { WriteIndented = true, MaxDepth = 32 }),
            ".md" => Encoding.UTF8.GetBytes($"# {title}\n\n" + string.Join("\n", lines.Select(x => "    " + x.ReplaceLineEndings(" "))) + "\n"),
            _ => throw new InvalidDataException("诊断报告使用 .json 或 .md 扩展名")
        };
        if (data.Length > 64 * 1024 * 1024) throw new InvalidDataException("diagnosis_budget");
        using var output = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        output.Write(data);
        output.Flush(true);
    }
}
