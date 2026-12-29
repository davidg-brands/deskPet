namespace Loupedeck.DeskPetPlugin
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    // The name-picking keys, shared by the Choose Name menu and the end of the Choose Pet menu.
    // Key names carry the animal ("name:dog/0") so they stay unique across animals; see
    // PetMenuFolder for why that matters.
    internal static class NameKeys
    {
        private const String Prefix = "name:";

        public static IEnumerable<String> For(Species species) =>
            species.Names.Take(8).Select((_, i) => $"{Prefix}{species.Id}/{i}");

        public static Boolean TryParse(String parameter, out String name)
        {
            name = null;
            if (!parameter.StartsWith(Prefix))
            {
                return false;
            }

            var parts = parameter.Substring(Prefix.Length).Split('/');
            if (parts.Length != 2 || !Int32.TryParse(parts[1], out var index))
            {
                return false;
            }

            var names = PetCatalog.FindSpecies(parts[0]).Names;
            if (index < 0 || index >= names.Length)
            {
                return false;
            }

            name = names[index];
            return true;
        }

        public static BitmapImage Image(String name, PluginImageSize imageSize) =>
            PetArt.DrawNameTag(imageSize, name, name == PetState.Name);
    }
}
