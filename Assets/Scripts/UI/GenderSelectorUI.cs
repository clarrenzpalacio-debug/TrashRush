using UnityEngine;
using UnityEngine.UI;

namespace TrashRush.UI
{
    /// <summary>
    /// A "CHARACTER: [MALE] [FEMALE]" row that is added to the Characters panel
    /// (in the main menu and in the game). The selected button is green.
    /// </summary>
    public class GenderSelectorUI : MonoBehaviour
    {
        private Image maleImage;
        private Image femaleImage;

        public static void Attach(Transform panel)
        {
            if (panel == null || panel.Find("GenderRow") != null) return;

            GameObject row = new GameObject("GenderRow", typeof(RectTransform));
            row.transform.SetParent(panel, false);
            UITheme.Center(row.GetComponent<RectTransform>(), new Vector2(0f, 160f), new Vector2(580f, 50f));

            Text label = UITheme.MakeText(row.transform, "Label", "CHARACTER:", 20, new Color(0.78f, 0.83f, 0.90f), FontStyle.Bold);
            label.alignment = TextAnchor.MiddleLeft;
            UITheme.Center(label.rectTransform, new Vector2(-205f, 0f), new Vector2(170f, 40f));

            GenderSelectorUI selector = row.AddComponent<GenderSelectorUI>();

            Button male = UITheme.MakeButton(row.transform, "MaleButton", "MALE", UITheme.GrayButton,
                new Vector2(-10f, 0f), new Vector2(170f, 46f), 22, delegate
                {
                    CharacterProfile.Gender = CharacterGender.Male;
                    selector.Refresh();
                });

            Button female = UITheme.MakeButton(row.transform, "FemaleButton", "FEMALE", UITheme.GrayButton,
                new Vector2(180f, 0f), new Vector2(170f, 46f), 22, delegate
                {
                    CharacterProfile.Gender = CharacterGender.Female;
                    selector.Refresh();
                });

            selector.maleImage = (Image)male.targetGraphic;
            selector.femaleImage = (Image)female.targetGraphic;
            selector.Refresh();
        }

        private void OnEnable()
        {
            Refresh();
        }

        private void Refresh()
        {
            if (maleImage == null || femaleImage == null) return;

            bool isMale = CharacterProfile.Gender == CharacterGender.Male;
            maleImage.color = isMale ? UITheme.GreenButton : UITheme.GrayButton;
            femaleImage.color = isMale ? UITheme.GrayButton : UITheme.GreenButton;
        }
    }
}
