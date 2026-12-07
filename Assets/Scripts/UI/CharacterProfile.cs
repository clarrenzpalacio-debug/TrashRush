using UnityEngine;

namespace TrashRush.UI
{
    public enum CharacterGender
    {
        Male = 0,
        Female = 1
    }

    /// <summary>
    /// The player's chosen character style (male or female). Saved with PlayerPrefs, so it is
    /// remembered next time. CharacterStyler listens to Changed and re-dresses the character.
    /// </summary>
    public static class CharacterProfile
    {
        private const string GenderKey = "TrashRush_Character_Gender";

        private static CharacterGender gender = CharacterGender.Male;
        private static bool loaded;

        /// <summary>Raised when the gender changes.</summary>
        public static event System.Action Changed;

        public static CharacterGender Gender
        {
            get
            {
                EnsureLoaded();
                return gender;
            }
            set
            {
                EnsureLoaded();
                if (gender == value) return;

                gender = value;
                PlayerPrefs.SetInt(GenderKey, (int)value);
                PlayerPrefs.Save();
                if (Changed != null) Changed();
            }
        }

        private static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            gender = PlayerPrefs.GetInt(GenderKey, 0) == 1 ? CharacterGender.Female : CharacterGender.Male;
        }
    }
}
