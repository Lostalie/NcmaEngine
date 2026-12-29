using System.Text.Json;
using Ncma.Scene;

namespace Ncma.Editor.Core;

// Local composition only. No descriptor, file paths or authority are exposed through Invoke.
// The store owns durable publication. Core still interprets every original scene operation.
public interface ISavedProjectParticipant : IEditCommandParticipant
{
    ParticipantMemento PrepareSaved(string file, ReadOnlySpan<byte> before, ReadOnlySpan<byte> after);
    void ObserveDocument(string file);
    void RequireOrdinaryEdit(string file, IReadOnlyList<Guid> changedObjects);
    void RequireSave(string? currentFile, string destination, string? savedHash);
}

public sealed partial class EditSession
{
    public const string SavedProjectPermission = "ncma.project.saved_edit";
    private ISavedProjectParticipant? savedProject;

    public bool IsSavedProjectHistory(bool redo)
    {
        Observe();
        int index = redo ? _cursor : _cursor - 1;
        return !_invalidated && index >= 0 && index < _history.Length &&
            _history[index].Participant?.Owner is ISavedProjectParticipant;
    }

    public void RegisterSavedProject(ISavedProjectParticipant store)
    {
        ArgumentNullException.ThrowIfNull(store);
        Observe();
        if (savedProject != null || _invoking || InteractionBusy || _invalidated || _frozen || _history.Length != 0)
            throw new InvalidOperationException("Saved project registration requires idle startup.");
        savedProject = store;
    }

    public CapabilityResult CommitSavedProject(ISavedProjectParticipant store, ulong expectedRevision,
        string label, OriginalEditCommand[] commands, Guid? selection, CapabilityPermissions permissions)
    {
        ArgumentNullException.ThrowIfNull(store);
        Writable(permissions, SavedProjectPermission);
        if (!ReferenceEquals(store, savedProject) || _file.Path is not { } path || State.Dirty)
            throw new EditRejectedException("project_requires_saved_scene");
        if (Revision != expectedRevision) throw new EditRejectedException("revision_conflict");
        if (!permissions.Allows("ncma.scene.transaction")) throw new EditRejectedException("scope_denied");
        _invoking = true;
        try
        {
            Runtime.World.ValidateName(label);
            var input = JsonSerializer.SerializeToElement(new { label, commands }, OutputJson);
            BatchCandidate batch;
            if (commands.Length == 0)
            {
                var bytes = _document.CaptureBytes();
                batch = new(bytes, SceneDocumentCodec.Decode(bytes), selection, [], new([], [], [], [], false));
            }
            else batch = BuildOriginalBatch(input, permissions);
            if (selection is Guid id && (!Exists(batch.After, id) || !permissions.ObjectAllowed(id)))
                throw new EditRejectedException("scope_denied");
            byte[] after = [];
            _ = _document.PrepareRestore(batch.After, expectedRevision, s => after = SceneDocumentCodec.Encode(s));
            ParticipantMemento prepared;
            using (_document.ReadOnly()) prepared = store.PrepareSaved(path, batch.Before, after);
            if ((long)prepared.Before.Length + prepared.After.Length > MaxHistoryBytes)
                throw new ArgumentException("Project history budget exceeded.");
            var owned = new ParticipantMemento((byte[])prepared.Before.Clone(), (byte[])prepared.After.Clone());
            using (_document.ReadOnly()) store.Authorize(owned);
            var request = new CapabilityRequest(ContractVersion, Guid.NewGuid(), SessionId, expectedRevision,
                SavedProjectPermission, input);
            return Commit(request, request.RequestId.ToString(), batch.After, batch.Before, label,
                SavedProjectPermission, null, selection, permissions: permissions, participant: new(store, owned),
                destructiveTargets: batch.Deletes, expectedAfterHash: Hash(after), requiredImpact: batch.Intent,
                savesCurrentFile: true);
        }
        finally { _invoking = false; }
    }

    private void RequireOrdinaryEdit(byte[] before, byte[] after, Guid[]? changed = null)
    {
        if (savedProject == null || _file.Path == null || before.AsSpan().SequenceEqual(after)) return;
        using var read = _document.ReadOnly();
        savedProject.RequireOrdinaryEdit(_file.Path, changed ?? Impact(before, after, null, null, false).Objects);
    }
}
