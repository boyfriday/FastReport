#if SKIA && FROPENSOURCE
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.IO;

namespace FastReport
{
    public static partial class FontManager
    {
        /// <summary>
        /// Adds a font from the specified file to this collection.
        /// </summary>
        /// <param name="filename">A System.String that contains the file name of the font to add.</param>
        /// <returns>true if the font is registered by application.</returns>
        public static bool AddFont(string filename)
        {
            bool success = false;
            if (File.Exists(filename))
            {
                bool isInstalled = CheckFontIsInstalled(filename);
                if (!isInstalled)
                {
                    PrivateFontCollection.AddFontFile(filename);
                    success = true;
                }
            }
            else
            {
                Debug.WriteLine($"Font file '{filename}' not found");
            }
            return success;
        }

        /// <summary>
        /// Checks whether the font from the specified file is installed in the system.
        /// </summary>
        /// <param name="filename">The path to the font file.</param>
        /// <returns>Returns true if the font is installed on the system, otherwise false.</returns>
        public static bool CheckFontIsInstalled(string filename)
        {
            using var tempFontCollection = new PrivateFontCollection();
            tempFontCollection.AddFontFile(filename);
            if (tempFontCollection.Families.Length == 0)
                return false;

            string fontName = tempFontCollection.Families[0].Name;
            using var installedFonts = new InstalledFontCollection();
            FontFamily[] fontFamilies = installedFonts.Families;

            return Array.Exists(fontFamilies, family => family.Name.Equals(fontName, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Adds a font contained in system memory to this collection.
        /// </summary>
        /// <param name="memory">The memory address of the font to add.</param>
        /// <param name="length">The memory length of the font to add.</param>
        public static void AddFont(IntPtr memory, int length)
        {
            PrivateFontCollection.AddMemoryFont(memory, length);
        }
    }
}
#endif
