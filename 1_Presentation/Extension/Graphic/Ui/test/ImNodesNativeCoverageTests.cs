using System;
using System.Runtime.InteropServices;
using Alis.Extension.Graphic.Ui.Extras.Node;
using Alis.Extension.Graphic.Ui.Test.Attributes;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     Verifies managed marshaling failures for ImNodes wrappers with unsupported native signatures.
    /// </summary>
    public class ImNodesNativeCoverageTests
    {
        /// <summary>Verifies style and IO accessors require supported native marshaling.</summary>
        [RequireImNodesSystemFact]
        public void StyleAndIoWrappers_ReportManagedMarshalingFailures()
        {
            ImNodesStyle style = new ImNodesStyle();
            Assert.ThrowsAny<TypeLoadException>(() => ImNodes.GetStyle());
            Assert.ThrowsAny<TypeLoadException>(() => ImNodes.GetIo());
            Assert.ThrowsAny<TypeLoadException>(() => ImNodes.StyleColorsClassic());
            Assert.ThrowsAny<TypeLoadException>(() => ImNodes.StyleColorsClassic(style));
            Assert.ThrowsAny<TypeLoadException>(() => ImNodes.StyleColorsDark());
            Assert.ThrowsAny<TypeLoadException>(() => ImNodes.StyleColorsDark(style));
            Assert.ThrowsAny<TypeLoadException>(() => ImNodes.StyleColorsLight());
            Assert.ThrowsAny<TypeLoadException>(() => ImNodes.StyleColorsLight(style));
        }

        /// <summary>Verifies mini-map and INI string wrappers reject unsupported native signatures.</summary>
        [RequireImNodesSystemFact]
        public void MiniMapAndIniStringWrappers_ReportMarshalDirectiveFailure()
        {
            ImNodesEditorContext editor = new ImNodesEditorContext();
            uint dataSize = 0;
            Assert.Throws<MarshalDirectiveException>(() => ImNodes.MiniMap());
            Assert.Throws<MarshalDirectiveException>(() => ImNodes.MiniMap(0.25f));
            Assert.Throws<MarshalDirectiveException>(() => ImNodes.MiniMap(0.25f, ImNodesMiniMapLocation.TopLeft));
            Assert.Throws<MarshalDirectiveException>(() => ImNodes.MiniMap(0.25f, ImNodesMiniMapLocation.TopLeft, null));
            Assert.Throws<MarshalDirectiveException>(() => ImNodes.MiniMap(0.25f, ImNodesMiniMapLocation.TopLeft, null, null));
            Assert.Throws<MarshalDirectiveException>(() => ImNodes.SaveCurrentEditorStateToIniString());
            Assert.Throws<MarshalDirectiveException>(() => ImNodes.SaveCurrentEditorStateToIniString(ref dataSize));
            Assert.Throws<MarshalDirectiveException>(() => ImNodes.SaveEditorStateToIniString(editor));
            Assert.Throws<MarshalDirectiveException>(() => ImNodes.SaveEditorStateToIniString(editor, ref dataSize));
        }
    }
}
