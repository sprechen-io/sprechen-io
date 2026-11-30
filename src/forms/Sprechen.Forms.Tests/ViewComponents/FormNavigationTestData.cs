using Sprechen.Forms.ViewComponents;

namespace Sprechen.Forms.Tests.ViewComponents;

internal static class FormNavigationTestData
{
    internal static FormNavigationModel CreateThreeFormNavigation(string currentFormId) =>
        new()
        {
            CurrentFormId = currentFormId,
            FormSequence = new[] { "form1", "form2", "form3" }
        };
}
