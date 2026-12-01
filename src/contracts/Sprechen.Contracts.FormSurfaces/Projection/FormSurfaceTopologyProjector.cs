using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.FormSurfaces;

namespace Sprechen.Contracts.FormSurfaces;

/// <summary>
/// Ordnet Felder und Feldgruppen vom Einstieg aus nach dem Vertrag an,
/// damit die Formularoberfläche dessen Struktur übernimmt.
/// </summary>
internal sealed class FormSurfaceTopologyProjector
{
    private readonly FormFieldGroupMetadataProjector _fieldGroupMetadataProjector;
    private readonly FormFieldProjector _fieldProjector;

    public FormSurfaceTopologyProjector(
        FormFieldGroupMetadataProjector fieldGroupMetadataProjector,
        FormFieldProjector fieldProjector)
    {
        _fieldGroupMetadataProjector = fieldGroupMetadataProjector ?? throw new ArgumentNullException(nameof(fieldGroupMetadataProjector));
        _fieldProjector = fieldProjector ?? throw new ArgumentNullException(nameof(fieldProjector));
    }

    public FormSurfaceDefinition Project(
        FormContract contract,
        string entryFieldGroupId,
        string requestedLanguage,
        PolitenessLevel politenessLevel,
        FormSurfaceProjectionIndex index,
        IReadOnlyDictionary<string, FieldConstraints> constraintsByFieldId)
    {
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentException.ThrowIfNullOrWhiteSpace(entryFieldGroupId);
        ArgumentException.ThrowIfNullOrWhiteSpace(requestedLanguage);
        ArgumentNullException.ThrowIfNull(index);
        ArgumentNullException.ThrowIfNull(constraintsByFieldId);

        if (!Enum.IsDefined(politenessLevel))
        {
            throw new ArgumentOutOfRangeException(nameof(politenessLevel), politenessLevel, "Unknown politeness level.");
        }

        var traversal = new Traversal(
            this,
            contract,
            requestedLanguage,
            politenessLevel,
            index,
            constraintsByFieldId);

        return traversal.Project(entryFieldGroupId);
    }

    private sealed class Traversal(
        FormSurfaceTopologyProjector projector,
        FormContract contract,
        string requestedLanguage,
        PolitenessLevel politenessLevel,
        FormSurfaceProjectionIndex index,
        IReadOnlyDictionary<string, FieldConstraints> constraintsByFieldId)
    {
        private readonly List<FormSurfaceField> _fields = new();
        private readonly Dictionary<string, FormSurfaceFieldGroupInfo> _fieldGroupsInfoById = new(StringComparer.Ordinal);
        private readonly HashSet<string> _visitedFieldGroups = new(StringComparer.Ordinal);
        private readonly HashSet<string> _addedFields = new(StringComparer.Ordinal);

        public FormSurfaceDefinition Project(string entryFieldGroupId)
        {
            VisitFieldGroup(entryFieldGroupId);
            return new FormSurfaceDefinition(entryFieldGroupId, _fieldGroupsInfoById, _fields);
        }

        private void VisitFieldGroup(string fieldGroupId)
        {
            if (!_visitedFieldGroups.Add(fieldGroupId))
            {
                return;
            }

            if (!index.FieldGroupsById.TryGetValue(fieldGroupId, out var fieldGroup))
            {
                throw new InvalidOperationException($"Form surface field group '{fieldGroupId}' was not found.");
            }

            _fieldGroupsInfoById.TryAdd(
                fieldGroupId,
                projector._fieldGroupMetadataProjector.Project(contract, fieldGroup, requestedLanguage, politenessLevel));

            foreach (var member in fieldGroup.Members)
            {
                if (member is null)
                {
                    continue;
                }

                if (string.Equals(member.Kind, MemberKinds.Field, StringComparison.OrdinalIgnoreCase))
                {
                    AddField(fieldGroupId, member);
                    continue;
                }

                if (string.Equals(member.Kind, MemberKinds.FieldGroup, StringComparison.OrdinalIgnoreCase))
                {
                    VisitFieldGroup(ResolveFieldGroupId(member));
                }
            }
        }

        private void AddField(string fieldGroupId, FieldGroupMember member)
        {
            var fieldId = ResolveFieldId(member);
            if (!_addedFields.Add(fieldId))
            {
                throw new InvalidOperationException("A modeled identifier was not an exact unique canonical key.");
            }

            if (!index.FieldsById.TryGetValue(fieldId, out var field))
            {
                throw new InvalidOperationException($"Form surface field '{fieldId}' was not found.");
            }

            var fieldConstraints = constraintsByFieldId.TryGetValue(fieldId, out var constraints)
                ? constraints
                : FieldConstraints.Empty;
            _fields.Add(projector._fieldProjector.Project(
                contract,
                field,
                fieldGroupId,
                index.VariablesById,
                fieldConstraints,
                requestedLanguage,
                politenessLevel));
        }
    }

    private static string ResolveFieldId(FieldGroupMember member)
    {
        if (string.IsNullOrWhiteSpace(member.FieldId))
        {
            throw new InvalidOperationException("Form surface field member is missing fieldId.");
        }

        return member.FieldId.Value.Value;
    }

    private static string ResolveFieldGroupId(FieldGroupMember member)
    {
        if (string.IsNullOrWhiteSpace(member.FieldGroupId))
        {
            throw new InvalidOperationException("Form surface field-group member is missing fieldGroupId.");
        }

        return member.FieldGroupId.Value.Value;
    }
}
