using System.IO;
using Spine.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Nyangjari.EditorTools
{
    /// <summary>Renders a skeleton's animation frame by frame (edit mode, isolated preview scene) to PNGs for review sheets.</summary>
    public static class SpinePreview
    {
        const string StraightMaterial = "Packages/com.esotericsoftware.spine.spine-unity/Runtime/spine-unity/Materials/UI-StraightAlphaTex/SkeletonGraphicDefault-Straight.mat";

        public static string Capture(string skeletonData, string skin, string animation, float seconds, int fps, string outDir, int size = 512)
        {
            var data = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(skeletonData);
            var material = AssetDatabase.LoadAssetAtPath<Material>(StraightMaterial);
            Directory.CreateDirectory(outDir);
            var scene = EditorSceneManager.NewPreviewScene();
            var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32);
            var shot = new Texture2D(size, size, TextureFormat.RGB24, false);
            try
            {
                var camera = new GameObject("Camera").AddComponent<Camera>();
                SceneManager.MoveGameObjectToScene(camera.gameObject, scene);
                camera.scene = scene;
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.82f, .88f, .94f);
                camera.targetTexture = rt;

                var canvas = new GameObject("Canvas", typeof(RectTransform)).AddComponent<Canvas>();
                SceneManager.MoveGameObjectToScene(canvas.gameObject, scene);
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 10f;

                var graphic = SkeletonGraphic.NewSkeletonGraphicGameObject(data, canvas.transform, material);
                graphic.rectTransform.anchoredPosition = new Vector2(0f, -size * .46f);
                graphic.rectTransform.localScale = Vector3.one * (size / 512f); // the skeleton is ~512 units tall
                graphic.MeshGenerator.settings.pmaVertexColors = false; // straight-alpha atlas
                graphic.initialSkinName = skin;
                graphic.Initialize(true);
                graphic.Skeleton.SetSkin(skin);
                graphic.Skeleton.SetSlotsToSetupPose();
                graphic.AnimationState.SetAnimation(0, animation, true);

                var frames = Mathf.RoundToInt(seconds * fps);
                for (var i = 0; i < frames; i++)
                {
                    graphic.Update(i == 0 ? 0f : 1f / fps);
                    graphic.LateUpdate();
                    Canvas.ForceUpdateCanvases();
                    camera.Render();
                    RenderTexture.active = rt;
                    shot.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                    shot.Apply();
                    RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(outDir, $"{skin}_{animation}_{i:000}.png"), shot.EncodeToPNG());
                }
                return $"{frames} frames of {skin}/{animation} -> {outDir}";
            }
            finally
            {
                RenderTexture.active = null;
                Object.DestroyImmediate(shot);
                rt.Release();
                Object.DestroyImmediate(rt);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
