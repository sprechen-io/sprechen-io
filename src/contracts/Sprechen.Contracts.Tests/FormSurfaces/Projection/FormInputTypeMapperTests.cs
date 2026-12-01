using Sprechen.Contracts.FormSurfaces;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Xunit;

namespace Sprechen.Contracts.Tests.FormSurfaces.Projection;

public sealed class FormInputTypeMapperTests
{
    private readonly FormSurfaceProjectionTestContractFactory _factory = new();

    [Fact]
    public void FormInputTypeMapper_MapInputType_MapsFormatHintsAndPresentationRules()
    {
        var mapper = new FormInputTypeMapper();
        var emailVariable = _factory.CreateVariable("emailVar", """{"kind":"string","formatHint":"email"}""");
        var multilineField = _factory.CreateField("comments", "commentsVar", "Kommentare");
        multilineField.PresentationHints = new FieldPresentationHints { MultilinePreferred = true };

        var emailType = mapper.MapInputType(ValueTypeKinds.String, emailVariable, _factory.CreateField("email", "emailVar", "E-Mail"), FieldConstraints.Empty, null);
        var textareaType = mapper.MapInputType(ValueTypeKinds.String, _factory.CreateVariable("commentsVar", """{"kind":"string"}"""), multilineField, FieldConstraints.Empty, null);
        var setType = mapper.MapInputType(ValueTypeKinds.Set, _factory.CreateVariable("tagsVar", """{"kind":"set"}"""), _factory.CreateField("tags", "tagsVar", "Tags"), FieldConstraints.Empty, []);

        Assert.Equal("email", emailType);
        Assert.Equal("textarea", textareaType);
        Assert.Equal("checkbox", setType);
    }

    [Fact]
    public void FormInputTypeMapper_MapInputType_WithNullField_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new FormInputTypeMapper().MapInputType(
            ValueTypeKinds.String,
            null,
            null!,
            FieldConstraints.Empty,
            null));
    }
}
