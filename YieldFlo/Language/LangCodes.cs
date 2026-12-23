using System.Windows.Forms;

namespace YieldFlo.Language
{
    /// <summary>
    /// Combo-box item that displays translated text but keeps the original
    /// English code, which is what gets stored in the database.
    /// </summary>
    internal sealed class CodeItem
    {
        public string Code { get; }
        public string Text { get; }

        public CodeItem(string code, string text)
        {
            Code = code;
            Text = string.IsNullOrEmpty(text) ? code : text;
        }

        public override string ToString() => Text;
    }

    /// <summary>
    /// Translates the fixed codes kept in the database (crop category, header type,
    /// job status) for display. The stored values stay in English so databases
    /// remain compatible between languages and with the upstream project.
    /// </summary>
    internal static class LangCodes
    {
        public static readonly string[] CropCategoryCodes = { "Cereal", "OilSeed", "Corn", "Pulse", "Other" };
        public static readonly string[] HeaderTypeCodes   = { "Draper", "Auger", "Corn" };

        public static string CropCategory(string code)
        {
            switch (code)
            {
                case "Cereal":  return Lang.lgCatCereal;
                case "OilSeed": return Lang.lgCatOilSeed;
                case "Corn":    return Lang.lgCatCorn;
                case "Pulse":   return Lang.lgCatPulse;
                case "Other":   return Lang.lgCatOther;
                default:        return code;
            }
        }

        public static string HeaderType(string code)
        {
            switch (code)
            {
                case "Draper": return Lang.lgHdrDraper;
                case "Auger":  return Lang.lgHdrAuger;
                case "Corn":   return Lang.lgHdrCorn;
                default:       return code;
            }
        }

        public static string JobStatus(string code)
        {
            switch (code)
            {
                case "New":      return Lang.lgStatusNew;
                case "Active":   return Lang.lgStatusActive;
                case "Complete": return Lang.lgStatusComplete;
                default:         return code;
            }
        }

        public static object[] CropCategoryItems()
        {
            var items = new object[CropCategoryCodes.Length];
            for (int i = 0; i < items.Length; i++)
                items[i] = new CodeItem(CropCategoryCodes[i], CropCategory(CropCategoryCodes[i]));
            return items;
        }

        public static object[] HeaderTypeItems()
        {
            var items = new object[HeaderTypeCodes.Length];
            for (int i = 0; i < items.Length; i++)
                items[i] = new CodeItem(HeaderTypeCodes[i], HeaderType(HeaderTypeCodes[i]));
            return items;
        }

        /// <summary>Index of the item with the given code, or -1.</summary>
        public static int IndexOfCode(ComboBox combo, string code)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                if (combo.Items[i] is CodeItem item && item.Code == code)
                    return i;
            }
            return -1;
        }

        /// <summary>Code of the selected item, or the fallback when nothing is selected.</summary>
        public static string SelectedCode(ComboBox combo, string fallback) =>
            (combo.SelectedItem as CodeItem)?.Code ?? fallback;
    }
}
