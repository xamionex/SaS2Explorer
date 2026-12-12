using SaS2Explorer.Utility;
using SaS2Explorer.UI;
using Color = Common.Color;

namespace SaS2Explorer.CacheObject.IValues
{
    /// <summary>
    /// Interactive color editor. The game's Common.Color uses byte fields
    /// (0-255) with float constructors, so we edit in the 0-255 domain and
    /// convert when assigning back to the owner.
    /// </summary>
    public class InteractiveColor : InteractiveValue
    {
        public Common.Color EditedColor;

        private Image colorImage;
        private readonly InputFieldRef[] inputs = new InputFieldRef[4];
        private readonly Slider[] sliders = new Slider[4];

        private ButtonRef applyButton;

        private static readonly string[] fieldNames = new[] { "R", "G", "B", "A" };

        public override void OnBorrowed(CacheObjectBase owner)
        {
            base.OnBorrowed(owner);

            if (applyButton?.GameObject != null)
                applyButton.GameObject.SetActive(owner.CanWrite);

            foreach (Slider slider in sliders)
            {
                if (slider != null)
                    slider.interactable = owner.CanWrite;
            }
            foreach (InputFieldRef input in inputs)
            {
                if (input?.InputField != null)
                    input.InputField.interactable = owner.CanWrite;
            }
        }

        // owner setting value to this
        public override void SetValue(object value)
        {
            OnOwnerSetValue(value);
        }

        private void OnOwnerSetValue(object value)
        {
            if (value is Common.Color c)
            {
                EditedColor = c;
                inputs[0].Text = c.R.ToString();
                inputs[1].Text = c.G.ToString();
                inputs[2].Text = c.B.ToString();
                inputs[3].Text = c.A.ToString();
                foreach (Slider slider in sliders)
                {
                    if (slider != null)
                        slider.maxValue = 255;
                }
            }
            else
            {
                EditedColor = Color.White;
                for (int i = 0; i < 4; i++)
                    inputs[i].Text = "255";
            }

            if (colorImage != null)
                colorImage.color = EditedColor;
        }

        // setting value to owner

        public void SetValueToOwner()
        {
            CurrentOwner.SetUserValue(EditedColor);
        }

        private void SetColorField(float val, int fieldIndex)
        {
            byte b = (byte)Math.Max(0, Math.Min(255, val));
            switch (fieldIndex)
            {
                case 0: EditedColor.R = b; break;
                case 1: EditedColor.G = b; break;
                case 2: EditedColor.B = b; break;
                case 3: EditedColor.A = b; break;
            }

            if (colorImage != null)
                colorImage.color = EditedColor;
        }

        private void OnInputChanged(string val, int fieldIndex)
        {
            try
            {
                float f = float.Parse(val);
                sliders[fieldIndex].value = f;
                SetColorField(f, fieldIndex);
            }
            catch (ArgumentException) { } // ignore bad user input
            catch (FormatException) { }
            catch (OverflowException) { }
            catch (Exception ex)
            {
                ExplorerCore.LogWarning("InteractiveColor OnInput: " + ex.ToString());
            }
        }

        private void OnSliderValueChanged(float val, int fieldIndex)
        {
            try
            {
                inputs[fieldIndex].Text = ((byte)val).ToString();
                SetColorField(val, fieldIndex);
            }
            catch (Exception ex)
            {
                ExplorerCore.LogWarning("InteractiveColor OnSlider: " + ex.ToString());
            }
        }

        // UI Construction

        public override UIObject CreateContent(UIObject parent)
        {
            UIRoot = new UIObject("InteractiveColor", parent);
            UIRoot.Rect = new UIRect(0, 0, 1000, 120);

            // color image helper
            var imgObj = new UIObject("ColorImageHelper", UIRoot);
            imgObj.Rect = new UIRect(4, 4, 90, 60);
            colorImage = imgObj.AddComponent<Image>();

            // apply button
            applyButton = UIFactory.CreateButton(UIRoot, "ApplyButton", "Apply", new Color(0.2f, 0.26f, 0.2f));
            applyButton.GameObject.Rect = new UIRect(4, 70, 90, 26);
            applyButton.OnClick += SetValueToOwner;

            for (int i = 0; i < 4; i++)
                AddEditorRow(i);

            return UIRoot;
        }

        internal void AddEditorRow(int index)
        {
            int y = 4 + index * 28;

            Text label = UIFactory.CreateLabel(UIRoot, "RowLabel", $"{fieldNames[index]}:",
                TextAnchor.MiddleLeft, Color.Cyan);
            label.gameObject.Rect = new UIRect(110, y, 30, 24);

            InputFieldRef input = UIFactory.CreateInputField(UIRoot, "Input", "...");
            input.GameObject.Rect = new UIRect(150, y, 70, 24);
            inputs[index] = input;
            int idx = index;
            input.OnValueChanged += (string val) => { OnInputChanged(val, idx); };

            UIObject sliderObj = UIFactory.CreateSlider(UIRoot, "Slider", out Slider slider);
            sliderObj.Rect = new UIRect(240, y + 4, 500, 16);
            sliders[index] = slider;
            slider.minValue = 0;
            slider.maxValue = 255;
            slider.value = 255;
            slider.OnValueChanged += (float val) => { OnSliderValueChanged(val, idx); };
        }
    }
}
