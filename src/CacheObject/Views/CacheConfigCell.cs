using SaS2Explorer.UI;
using SaS2Explorer.Utility;

namespace SaS2Explorer.CacheObject.Views
{
    /// <summary>Cell for config entries: name label + toggle/input + apply.</summary>
    public class ConfigEntryCell : CacheObjectCell
    {
        public override void BuildUI()
        {
            base.BuildUI();

            // Type label
            var typeLabelObj = UIFactory.CreateUIObject("TypeLabel", UIRoot);
            typeLabelObj.Rect = new UIRect(1300, 2, 140, 26);
            var typeLabel = typeLabelObj.AddComponent<Text>();
            typeLabel.fontSize = 11;
            typeLabel.color = SignatureHighlighter.KeywordBlue;

            // Toggle text color
            ToggleText.color = SignatureHighlighter.KeywordBlue;
        }

        public void SetTypeLabel(string typeName)
        {
            var text = UIRoot.GetComponentInChildren<Text>();
            // Type label is the last created Text in the row; keep it simple:
            // the value label area shows the type for config entries.
            ValueLabel.text = typeName + ": " + ValueLabel.text;
        }
    }
}
