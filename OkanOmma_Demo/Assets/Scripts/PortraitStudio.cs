using System.Collections.Generic;
using UnityEngine;

namespace Okan
{
    // 3D 캐릭터를 화면 밖에서 렌더해 UI 초상화(RenderTexture)로 쓰는 스튜디오
    public class PortraitStudio : MonoBehaviour
    {
        readonly Dictionary<string, RenderTexture> _rts = new Dictionary<string, RenderTexture>();
        readonly Dictionary<string, GameObject> _models = new Dictionary<string, GameObject>();
        int _slot;
        public BoardView Board;

        public RenderTexture Get(string model, bool fullBody)
        {
            string key = model + (fullBody ? "_full" : "_face");
            if (_rts.TryGetValue(key, out var rt)) return rt;
            if (!_models.TryGetValue(model, out var go))
            {
                go = Board.SpawnModel(model, 1.6f);
                if (go == null) return null;
                go.transform.SetParent(transform, true);
                go.transform.position = new Vector3(200 + _slot * 8, -50, 0);
                go.transform.rotation = Quaternion.Euler(0, 180, 0);
                go.AddComponent<Spinner>().speed = 0;
                _models[model] = go;
                _slot++;
            }
            rt = new RenderTexture(fullBody ? 320 : 200, fullBody ? 420 : 200, 16, RenderTextureFormat.ARGB32);
            var cgo = new GameObject("PortraitCam_" + key);
            cgo.transform.SetParent(transform, false);
            var cam = cgo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = fullBody ? new Color(0.99f, 0.95f, 0.87f, 1f) : new Color(0.93f, 0.88f, 0.80f, 1f);
            cam.targetTexture = rt;
            cam.fieldOfView = fullBody ? 30 : 22;
            Vector3 p = go.transform.position;
            if (fullBody)
            {
                cam.transform.position = p + new Vector3(0, 0.85f, -3.4f);
                cam.transform.LookAt(p + new Vector3(0, 0.8f, 0));
            }
            else
            {
                cam.transform.position = p + new Vector3(0, 1.3f, -1.6f);
                cam.transform.LookAt(p + new Vector3(0, 1.22f, 0));
            }
            // 스튜디오 조명용 보드 밖 공간에는 같은 방향광이 적용됨
            _rts[key] = rt;
            return rt;
        }

        public void SetSpin(string model, float speed)
        {
            if (_models.TryGetValue(model, out var go))
            {
                go.GetComponent<Spinner>().speed = speed;
                if (speed == 0) go.transform.rotation = Quaternion.Euler(0, 180, 0);
            }
        }
    }
}
