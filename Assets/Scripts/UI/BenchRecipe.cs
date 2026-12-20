using System.Collections.Generic;
using System.Text;
using MolecularLab.Chemistry;

namespace MolecularLab.UI
{
    internal static class BenchRecipe
    {
        public static string Title(LevelSO level)
        {
            string title = level == null ? string.Empty : level.Title.Trim();
            int separator = title.IndexOf('—');
            if (separator >= 0)
                title = title.Substring(separator + 1).Trim();

            if (title.Length == 0)
                return "Make a molecule";

            return char.ToUpperInvariant(title[0]) + title.Substring(1).ToLowerInvariant();
        }

        public static string Number(LevelSO level)
        {
            string title = level == null ? string.Empty : level.Title;
            int separator = title.IndexOf('—');
            return separator >= 0 ? title.Substring(0, separator).Trim() : string.Empty;
        }

        public static string Formula(string formula)
        {
            if (string.IsNullOrEmpty(formula))
                return string.Empty;

            var formatted = new StringBuilder();
            bool inSubscript = false;
            bool hasElement = false;
            foreach (char character in formula)
            {
                bool isSubscript = hasElement && character >= '0' && character <= '9';
                if (isSubscript && !inSubscript)
                    formatted.Append("<size=65%><voffset=-0.20em>");
                else if (!isSubscript && inSubscript)
                    formatted.Append("</voffset></size>");

                formatted.Append(character);
                inSubscript = isSubscript;
                hasElement = hasElement || char.IsLetter(character);
            }

            if (inSubscript)
                formatted.Append("</voffset></size>");

            return formatted.ToString();
        }

        public static string Summary(LevelSO level)
        {
            if (level == null || level.Stage2 == null)
                return "You finished\nthe experiment!";

            var products = new List<ReactionRecipeSO.CompoundCount>();
            foreach (var output in level.Stage2.Outputs)
            {
                if (output.compound != null && output.count > 0)
                    products.Add(output);
            }

            if (products.Count == 0)
                return "You finished\nthe experiment!";

            if (products.Count == 1)
            {
                var product = products[0];
                return $"You made {product.count} {ProductUnit(product)}\nof {ProductName(product.compound)}!";
            }

            var descriptions = new List<string>(products.Count);
            foreach (var product in products)
                descriptions.Add($"{product.count} {ProductName(product.compound)} {ProductUnit(product)}");

            if (descriptions.Count == 2)
                return $"You made {descriptions[0]}\nand {descriptions[1]}!";

            string earlierProducts = string.Join(", ", descriptions.GetRange(0, descriptions.Count - 1));
            return $"You made {earlierProducts},\nand {descriptions[descriptions.Count - 1]}!";
        }

        private static string ProductName(CompoundSO compound)
        {
            if (compound.Formula == "Fe2O3")
                return "iron(III) oxide";

            return string.IsNullOrWhiteSpace(compound.CompoundName)
                ? compound.Formula
                : compound.CompoundName.Trim().ToLowerInvariant();
        }

        private static string ProductUnit(ReactionRecipeSO.CompoundCount product)
        {
            string singular = product.compound.Formula == "Fe2O3" ? "formula unit" : "molecule";
            return product.count == 1 ? singular : singular + "s";
        }
    }
}
