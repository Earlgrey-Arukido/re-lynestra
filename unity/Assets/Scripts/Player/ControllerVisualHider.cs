using UnityEngine;

namespace ReLynestra.Player
{
    /// <summary>
    /// XRコントローラーの白モデルとテレポート用レイを消す小物。
    /// （手の表示はプロトタイプ流用のAvatarPlaceholderが担当）
    /// </summary>
    public class ControllerVisualHider : MonoBehaviour
    {
        private float timer;

        private void LateUpdate()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = 1f;
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "Controller") continue;
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                    r.enabled = false;
                foreach (var b in t.GetComponentsInChildren<Behaviour>(true))
                    if (b.GetType().Name.Contains("RayInteractor")) b.enabled = false;
            }
        }
    }
}
