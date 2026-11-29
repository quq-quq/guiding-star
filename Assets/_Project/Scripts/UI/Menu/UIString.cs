using System;

namespace ShadowTan.UI
{
    [Serializable]
    public sealed class UIString
    {
        public string key;
        public string ru;
        public string en;

        public UIString(string key, string ru, string en)
        {
            this.key = key;
            this.ru = ru;
            this.en = en;
        }
    }
}
