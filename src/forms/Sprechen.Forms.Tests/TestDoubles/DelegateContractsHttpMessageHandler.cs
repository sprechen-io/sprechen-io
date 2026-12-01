using System.Net;

namespace Sprechen.Forms.Tests.TestDoubles;

internal sealed class DelegateContractsHttpMessageHandler : HttpMessageHandler
{
    private readonly CatalogEndpoints _catalog;
    private readonly FormEndpoints _form;

    public DelegateContractsHttpMessageHandler(CatalogEndpoints catalog, FormEndpoints form)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _form = form ?? throw new ArgumentNullException(nameof(form));
    }

    public static DelegateContractsHttpMessageHandler ForFormsCatalog(
        Func<CancellationToken, Task<Stream>> getCatalog,
        Func<string, string, CancellationToken, Task<Stream>> getApplicationSelectionDialog,
        Func<string, string, CancellationToken, Task<Stream>> getApplicationSelectionDialogProfile)
    {
        ArgumentNullException.ThrowIfNull(getCatalog);
        ArgumentNullException.ThrowIfNull(getApplicationSelectionDialog);
        ArgumentNullException.ThrowIfNull(getApplicationSelectionDialogProfile);

        return new DelegateContractsHttpMessageHandler(
            new CatalogEndpoints
            {
                GetCatalog = getCatalog,
                GetApplicationSelectionDialog = getApplicationSelectionDialog,
                GetApplicationSelectionDialogProfile = getApplicationSelectionDialogProfile
            },
            new FormEndpoints());
    }

    public static DelegateContractsHttpMessageHandler ForFormContract(
        Func<string, string, string, CancellationToken, Task<Stream>> getForm,
        Func<string, string, CancellationToken, Task<Stream>> getFieldDefinitions,
        Func<string, string, CancellationToken, Task<Stream>> getVariableDefinitions,
        Func<string, string, CancellationToken, Task<Stream>>? getFormVoiceProfile = null)
    {
        ArgumentNullException.ThrowIfNull(getForm);
        ArgumentNullException.ThrowIfNull(getFieldDefinitions);
        ArgumentNullException.ThrowIfNull(getVariableDefinitions);

        var form = new FormEndpoints
        {
            GetForm = getForm,
            GetFieldDefinitions = getFieldDefinitions,
            GetVariableDefinitions = getVariableDefinitions,
            GetFormVoiceProfile = getFormVoiceProfile ?? FormEndpoints.UnexpectedVoiceProfile,
            GetFormVoiceProfileSchema = getFormVoiceProfile is null ? FormEndpoints.UnexpectedVoiceProfileSchema : UnexpectedSchema
        };

        return new DelegateContractsHttpMessageHandler(new CatalogEndpoints(), form);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var stream = await ResolveAsync(request.RequestUri, cancellationToken).ConfigureAwait(false);
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StreamContent(stream),
            RequestMessage = request
        };
    }

    private Task<Stream> ResolveAsync(Uri? requestUri, CancellationToken cancellationToken)
    {
        var path = requestUri?.AbsolutePath;
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new InvalidOperationException("Contracts API test request did not contain a path.");
        }

        var segments = path.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length < 2 || !string.Equals(segments[0], "contracts", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Unsupported contracts API test path '{path}'.");
        }

        if (segments is ["contracts", "forms-catalog"])
        {
            return _catalog.GetCatalog(cancellationToken);
        }

        if (segments is ["contracts", "field-definitions", var fieldDefinitionsId, var catalogVersion])
        {
            return _form.GetFieldDefinitions(Decode(fieldDefinitionsId), Decode(catalogVersion), cancellationToken);
        }

        if (segments is ["contracts", "variable-definitions", var variableDefinitionsId, var variableCatalogVersion])
        {
            return _form.GetVariableDefinitions(Decode(variableDefinitionsId), Decode(variableCatalogVersion), cancellationToken);
        }

        if (segments is ["contracts", "form-voice-profiles", var formVoiceProfileId, var profileVersion])
        {
            return _form.GetFormVoiceProfile(Decode(formVoiceProfileId), Decode(profileVersion), cancellationToken);
        }

        if (segments is ["contracts", "application-selection-dialogs", var selectionDialogId, var modelVersion])
        {
            return _catalog.GetApplicationSelectionDialog(Decode(selectionDialogId), Decode(modelVersion), cancellationToken);
        }

        if (segments is ["contracts", "application-selection-dialog-profiles", var profileId, var selectionProfileVersion])
        {
            return _catalog.GetApplicationSelectionDialogProfile(Decode(profileId), Decode(selectionProfileVersion), cancellationToken);
        }

        if (segments is ["contracts", "schemas", var schemaId])
        {
            return ResolveSchemaAsync(schemaId, cancellationToken);
        }

        if (segments is ["contracts", var applicationId, var formId, var contractVersion])
        {
            return _form.GetForm(Decode(applicationId), Decode(formId), Decode(contractVersion), cancellationToken);
        }

        throw new InvalidOperationException($"Unsupported contracts API test path '{path}'.");
    }

    private Task<Stream> ResolveSchemaAsync(string schemaId, CancellationToken cancellationToken)
    {
        return schemaId switch
        {
            "forms-catalog" => _catalog.GetCatalogSchema(cancellationToken),
            "field-definitions" => _form.GetFieldDefinitionsSchema(cancellationToken),
            "variable-definitions" => _form.GetVariableDefinitionsSchema(cancellationToken),
            "form-voice-profile" => _form.GetFormVoiceProfileSchema(cancellationToken),
            "application-selection-dialog" => _catalog.GetApplicationSelectionDialogSchema(cancellationToken),
            "application-selection-dialog-profile" => _catalog.GetApplicationSelectionDialogProfileSchema(cancellationToken),
            "form-contract" => _form.GetFormSchema(cancellationToken),
            _ => throw new InvalidOperationException($"Unsupported contracts API schema test path '{schemaId}'.")
        };
    }

    private static string Decode(string value)
    {
        return Uri.UnescapeDataString(value);
    }

    private static Task<Stream> UnexpectedSchema(CancellationToken cancellationToken)
    {
        throw new InvalidOperationException("Schema should not be requested.");
    }

    internal sealed class CatalogEndpoints
    {
        public Func<CancellationToken, Task<Stream>> GetCatalog { get; init; } =
            _ => throw new InvalidOperationException("Catalog should not be requested.");
        public Func<string, string, CancellationToken, Task<Stream>> GetApplicationSelectionDialog { get; init; } =
            (_, _, _) => throw new InvalidOperationException("Selection dialog model should not be requested.");
        public Func<string, string, CancellationToken, Task<Stream>> GetApplicationSelectionDialogProfile { get; init; } =
            (_, _, _) => throw new InvalidOperationException("Selection dialog profile should not be requested.");

        public Func<CancellationToken, Task<Stream>> GetCatalogSchema { get; init; } = UnexpectedSchema;
        public Func<CancellationToken, Task<Stream>> GetApplicationSelectionDialogSchema { get; init; } = UnexpectedSchema;
        public Func<CancellationToken, Task<Stream>> GetApplicationSelectionDialogProfileSchema { get; init; } = UnexpectedSchema;
    }

    internal sealed class FormEndpoints
    {
        public Func<string, string, string, CancellationToken, Task<Stream>> GetForm { get; init; } =
            (_, _, _, _) => throw new InvalidOperationException("Form contract should not be requested.");
        public Func<string, string, CancellationToken, Task<Stream>> GetFieldDefinitions { get; init; } =
            (_, _, _) => throw new InvalidOperationException("Field catalog should not be requested.");
        public Func<string, string, CancellationToken, Task<Stream>> GetVariableDefinitions { get; init; } =
            (_, _, _) => throw new InvalidOperationException("Variable catalog should not be requested.");
        public Func<string, string, CancellationToken, Task<Stream>> GetFormVoiceProfile { get; init; } = UnexpectedVoiceProfile;

        public Func<CancellationToken, Task<Stream>> GetFormSchema { get; init; } = UnexpectedSchema;
        public Func<CancellationToken, Task<Stream>> GetFieldDefinitionsSchema { get; init; } = UnexpectedSchema;
        public Func<CancellationToken, Task<Stream>> GetVariableDefinitionsSchema { get; init; } = UnexpectedSchema;
        public Func<CancellationToken, Task<Stream>> GetFormVoiceProfileSchema { get; init; } = UnexpectedVoiceProfileSchema;

        public static Task<Stream> UnexpectedVoiceProfile(string profileId, string version, CancellationToken cancellationToken)
        {
            throw new InvalidOperationException("Form voice profile should not be requested.");
        }

        public static Task<Stream> UnexpectedVoiceProfileSchema(CancellationToken cancellationToken)
        {
            throw new InvalidOperationException("Form voice profile schema should not be requested.");
        }
    }
}
