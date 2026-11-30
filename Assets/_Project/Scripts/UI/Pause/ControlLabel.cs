using System;

namespace ShadowTan.UI
{
    // Подпись к стрелке на схеме управления: по-русски и по-китайски.
    [Serializable]
    public sealed class ControlLabel
    {
        public string ru;
        public string zh;

        public ControlLabel(string ru, string zh)
        {
            this.ru = ru;
            this.zh = zh;
        }
    }
}
