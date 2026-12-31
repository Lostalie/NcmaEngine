using System.Text.Json;
using Ncma.Mobile;

namespace Ncma.Editor.Services;

public sealed record MiniGameTarget(string Profile, string Platform, int Version, int ProgressFormat = 2)
{
    public static MiniGameTarget Read(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length is 0 or > 4096) throw new InvalidDataException("minigame_target_size");
        using var doc = JsonDocument.Parse(stream);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Count()!=6 ||
            !root.TryGetProperty("schemaVersion",out var schema) || schema.GetInt32()!=1 ||
            !root.TryGetProperty("renderer",out var view) || view.GetString()!="MiniGameCanvas" ||
            !root.TryGetProperty("profile",out var profile) || profile.GetString() is not string id ||
            !root.TryGetProperty("platform",out var platform) || platform.GetString() is not string os ||
            !root.TryGetProperty("versionCode",out var version) || !version.TryGetInt32(out int code) ||
            !root.TryGetProperty("progressFormat",out var format) || !format.TryGetInt32(out int progress))
            throw new InvalidDataException("minigame_target_schema");
        var target = new MiniGameTarget(id,os,code,progress);
        target.Validate();
        return target;
    }

    internal void Validate()
    {
        if (string.IsNullOrWhiteSpace(Profile) || Platform is not ("wechat" or "douyin" or "kuaishou" or "all") ||
            Version is < 1 or > 2100000000 || ProgressFormat is not (1 or 2))
            throw new InvalidDataException("minigame_target_invalid");
    }
}

public sealed record MiniGameReview(MiniGameTarget Target, Guid Project, string Hash, string ContentHash,
    string Slot, string Entry, int Scenes, int Scripts, int Items, long ContentBytes, string Destination,
    string Title, string SourceHash, string Recipe, int Width, int Height);

public sealed partial class GameExportWorkspace
{
    public MiniGameReview ReviewMiniGame(MiniGameTarget target,string output)
    {
        Verify();
        Discard();
        target.Validate();
        var capture = CaptureMobile(target.Profile,$"org.ncma.mg.p{ProjectId:N}",target.Version,target.ProgressFormat,output,FlatContent.MiniGameFormat);
        var data = capture.Content;
        var review = new MiniGameReview(target,data.Project,"",capture.Digest,data.Slot,data.Entry,data.Levels.Length,
            capture.Scripts,data.Items.Length,data.Files.Sum(f => (long)f.Size) + capture.Files["Assets/content.ncma"].Length,
            capture.Source.Options.OutputDirectory,data.Title,capture.Source.Hash,FlatContent.MiniGameFormat,data.Width,data.Height);
        review = review with { Hash = SealMobile(capture,review) };
        mobile = new(review,review.Hash,capture);
        return review;
    }

    public void StageMiniGame(MiniGameReview reviewed,string approvedHash) =>
        WriteMobileInputs(reviewed,approvedHash,null);
}
