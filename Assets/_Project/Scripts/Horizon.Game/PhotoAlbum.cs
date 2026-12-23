using System;
using System.IO;
using UnityEngine;

namespace Horizon.Game
{
    /// <summary>Where pictures go: the phone's own gallery, and a small copy of each motif for the journal.</summary>
    public static class PhotoAlbum
    {
        private const int ThumbWidth = 480;
        private const int ThumbHeight = 270;

        public static string KeyOf(string region) => "Motif." + region;

        private static string ThumbOf(int region) =>
            Path.Combine(Application.persistentDataPath, $"motif_{region}.jpg");

        /// <summary>
        /// Puts the picture where the gallery shows it. False where there is no such place, and the caller
        /// writes a file of its own.
        /// </summary>
        public static bool ToGallery(byte[] png, string file)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                // Before Android 10 this needs a permission to write to storage. A picture is not worth
                // asking for one.
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    if (version.GetStatic<int>("SDK_INT") < 29)
                    {
                        return false;
                    }
                }

                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
                using (var media = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
                using (var folder = media.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI"))
                using (var values = new AndroidJavaObject("android.content.ContentValues"))
                {
                    values.Call("put", "_display_name", file);
                    values.Call("put", "mime_type", "image/png");
                    values.Call("put", "relative_path", "Pictures/Horizon");
                    using (var uri = resolver.Call<AndroidJavaObject>("insert", folder, values))
                    {
                        if (uri == null)
                        {
                            return false;
                        }

                        using (var stream = resolver.Call<AndroidJavaObject>("openOutputStream", uri))
                        {
                            stream.Call("write", (sbyte[])(Array)png);
                            stream.Call("close");
                        }
                    }
                }

                return true;
            }
            catch (Exception problem)
            {
                Debug.LogWarning($"[Horizon] The picture did not reach the gallery: {problem.Message}");
                return false;
            }
#else
            return false;
#endif
        }

        public static void KeepThumb(int region, Texture2D shot)
        {
            // The middle of the picture at the journal's shape, whatever shape the screen has.
            float wide = shot.width / (float)shot.height, wanted = ThumbWidth / (float)ThumbHeight;
            Vector2 scale = wide > wanted ? new Vector2(wanted / wide, 1f) : new Vector2(1f, wide / wanted);

            RenderTexture small = RenderTexture.GetTemporary(ThumbWidth, ThumbHeight, 0, RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.sRGB);
            RenderTexture was = RenderTexture.active;
            Graphics.Blit(shot, small, scale, (Vector2.one - scale) * 0.5f);
            RenderTexture.active = small;
            var thumb = new Texture2D(ThumbWidth, ThumbHeight, TextureFormat.RGB24, false);
            thumb.ReadPixels(new Rect(0f, 0f, ThumbWidth, ThumbHeight), 0, 0);
            thumb.Apply();
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(small);

            File.WriteAllBytes(ThumbOf(region), thumb.EncodeToJPG(86));
            UnityEngine.Object.Destroy(thumb);
        }

        /// <summary>The kept picture of a region's motif, or null. The caller owns the texture.</summary>
        public static Texture2D LoadThumb(int region)
        {
            string path = ThumbOf(region);
            if (!File.Exists(path))
            {
                return null;
            }

            var texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (texture.LoadImage(File.ReadAllBytes(path)))
            {
                return texture;
            }

            UnityEngine.Object.Destroy(texture);
            return null;
        }
    }
}
