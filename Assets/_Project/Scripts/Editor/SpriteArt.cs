using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace RunicRealm.EditorTools
{
    /// <summary>
    /// Drawn pictures of mobs and characters: gives new files in Art/Sprites/Mobs, Characters and Portraits
    /// the right import settings, and the menu item puts them into the mobs and characters with the same file name.
    /// </summary>
    public class SpriteArt : AssetPostprocessor
    {
        private const string Root = "Assets/_Project/Art/Sprites/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root + "Mobs/") && !assetPath.StartsWith(Root + "Characters/")
                && !assetPath.StartsWith(Root + "Portraits/")) return;

            var importer = (TextureImporter)assetImporter;
            if (!importer.importSettingsMissing) return; // settings changed by hand are kept

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            // The whole picture is 1 unit high; the size of a mob comes from MobData.size
            importer.GetSourceTextureWidthAndHeight(out _, out int height);
            importer.spritePixelsPerUnit = Mathf.Max(1, height);

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect; // the outline is drawn by the shader inside the whole picture
            importer.SetTextureSettings(settings);
        }

        [MenuItem("RunicRealm/Assign Drawn Sprites")]
        private static void Assign()
        {
            var missing = new StringBuilder();
            int assigned = 0;
            assigned += Fill<MobData>("Assets/_Project/Data/Mobs", "Mobs", "sprite", missing);
            assigned += Fill<CharacterData>("Assets/_Project/Data/Characters", "Characters", "sprite", missing);
            assigned += Fill<CharacterData>("Assets/_Project/Data/Characters", "Portraits", "portrait", missing);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SpriteArt] Pictures found: {assigned}. Not drawn yet:{missing}");
        }

        private static int Fill<T>(string dataFolder, string artFolder, string field, StringBuilder missing) where T : ScriptableObject
        {
            int found = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { dataFolder }))
            {
                var data = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                string path = $"{Root}{artFolder}/{data.name}.png";
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (data.name.EndsWith("_Stub") || data.name == "TestMob") continue; // only for tests
                if (sprite == null)
                {
                    // A picture put into the field by hand stays there
                    missing.Append($"\n{artFolder}/{Path.GetFileName(path)}");
                    continue;
                }
                var serialized = new SerializedObject(data);
                serialized.FindProperty(field).objectReferenceValue = sprite;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(data);
                found++;
            }
            return found;
        }
    }
}
