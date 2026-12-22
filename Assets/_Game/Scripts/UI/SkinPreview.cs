using UnityEngine;

namespace LittleNinja
{
    /// <summary>
    /// Live pictures of every skin for the store: the real hero model in each colourway stands in a row far below
    /// the level, and a small camera films them into one strip that the store cards show slice by slice.
    /// </summary>
    public class SkinPreview : MonoBehaviour
    {
        public RenderTexture texture;
        GameObject _stage;

        public static SkinPreview Create(GameObject owner)
        {
            var p = owner.AddComponent<SkinPreview>();
            int n = Skins.All.Length;
            p.texture = new RenderTexture(256 * n, 384, 16, RenderTextureFormat.ARGB32);
            p._stage = new GameObject("SkinPreviewStage");
            p._stage.transform.position = new Vector3(0f, -400f, 0f);
            for (int i = 0; i < n; i++)
            {
                var holder = new GameObject("Skin" + i);
                holder.transform.SetParent(p._stage.transform, false);
                holder.transform.localPosition = new Vector3(i, 0f, 0f);
                var rig = StickRig.Create(holder.transform, Skins.Spec(i));
                rig.model.localRotation = Quaternion.Euler(0f, 158f, 0f);
                var anim = rig.gameObject.AddComponent<PoseAnimator>();
                anim.rig = rig; anim.clips = PoseLibrary.Hero;
                anim.Play("idle");
            }
            var cam = new GameObject("PreviewCamera").AddComponent<Camera>();
            cam.transform.SetParent(p._stage.transform, false);
            cam.transform.localPosition = new Vector3((n - 1) * 0.5f, 0.66f, -10f);
            cam.orthographic = true; cam.orthographicSize = 0.75f;          // each skin gets a 1 x 1.5 slice
            cam.nearClipPlane = 1f; cam.farClipPlane = 30f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.targetTexture = p.texture;
            cam.depth = -10f;
            return p;
        }

        void OnDestroy()
        {
            if (_stage != null) Destroy(_stage);
            if (texture != null) texture.Release();
        }
    }
}
