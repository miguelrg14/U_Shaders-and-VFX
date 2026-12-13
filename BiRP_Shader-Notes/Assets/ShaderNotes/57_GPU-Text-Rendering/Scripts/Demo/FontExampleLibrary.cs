using UnityEngine;

namespace TextRendering.Demo
{
    public static class FontExampleLibrary
    {
        // Only the fonts shipped in StreamingAssets/TextRendering; explicit values keep the ones saved in the scene
        public enum TypeFace
        {
            JetBrainsMono = 0,
            MapleMono = 1,
            OpenSans = 3,
            LibreBaskerville = 4,
            RobotoSlab = 5,
            Shrikhand = 6,
            Pacifico = 7,
            Pixelify = 9
        }

        public enum Variant
        {
            Regular,
            Bold
        }

        static readonly Entry[] entries =
        {
            new Entry(TypeFace.JetBrainsMono, "JetBrains-Mono", "JetBrainsMonoNL-Regular", "JetBrainsMono-Bold"),
            new Entry(TypeFace.OpenSans, "OpenSans", "OpenSans-Regular", "OpenSans-Bold"),
            new Entry(TypeFace.MapleMono, "MapleMono", "MapleMono-Regular", "MapleMono-Bold"),
            new Entry(TypeFace.LibreBaskerville, "LibreBaskerville", "LibreBaskerville-Regular", "LibreBaskerville-Bold"),
            new Entry(TypeFace.RobotoSlab, "RobotoSlab", "RobotoSlab-Regular", "RobotoSlab-Bold"),
            new Entry(TypeFace.Shrikhand, "Shrikhand", "Shrikhand-Regular", "Shrikhand-Regular"),
            new Entry(TypeFace.Pacifico, "Pacifico", "Pacifico-Regular", "Pacifico-Regular"),
            new Entry(TypeFace.Pixelify, "Pixelify", "PixelifySans-Regular", "PixelifySans-Bold"),
        };

        public static string GetFontPath(TypeFace typeface, Variant variant)
        {
            foreach (Entry entry in entries)
            {
                if (entry.TypeFace == typeface)
                {
                    // Only one weight of each font is shipped: fall back to the other one if the file is missing
                    string path = variant == Variant.Regular ? entry.PathRegular : entry.PathBold;
                    string other = variant == Variant.Regular ? entry.PathBold : entry.PathRegular;
                    return System.IO.File.Exists(path) ? path : other;
                }
            }
            return string.Empty;
        }


        public struct Entry
        {
            public TypeFace TypeFace;
            public string PathRegular;
            public string PathBold;

            public Entry(TypeFace typeFace, string directory, string nameRegular, string nameBold)
            {
                TypeFace = typeFace;
                PathRegular = MakePath(nameRegular);
                PathBold = MakePath(nameBold);

                string MakePath(string name) => System.IO.Path.Combine(Application.streamingAssetsPath, "TextRendering", directory, name + ".ttf");
            }
        }
    }
}