using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// The UI text of the game. The pixel font of the headings (UiKit.TitleFont) has no Russian capital П and О and no arrow,
    /// so in it they are shown with signs of the same look. The texts in the code and data stay ordinary.
    /// </summary>
    public class PixelText : Text
    {
        public override string text
        {
            get => base.text;
            set => base.text = font == UiKit.TitleFont ? Fix(value) : value; // set the font before the text
        }

        /// <summary>For headings placed in the scene, which are not a PixelText.</summary>
        public static string Fix(string value) => string.IsNullOrEmpty(value)
            ? value
            : value.Replace('\u041F', '\u03A0')  // Russian П → Greek Pi
                   .Replace('\u041E', 'O')       // Russian О → Latin O
                   .Replace('\u2192', '\u203A'); // → becomes ›
    }
}
