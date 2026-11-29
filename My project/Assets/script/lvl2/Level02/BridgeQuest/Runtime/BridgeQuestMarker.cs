using UnityEngine;

namespace Level02.BridgeMission
{
    public sealed class BridgeQuestMarker : MonoBehaviour
    {
        public Transform target;
        public Camera view;
        public string caption;

        private QuestBeacon beacon;
        private bool createdBeacon;
        private bool showing;
        private GUISkin skin;
        private GUIStyle box;

        public void Show(Transform destination, string text, Camera camera)
        {
            target = destination;
            caption = text;
            view = camera;

            if (!target || !isActiveAndEnabled)
            {
                Hide();
                return;
            }

            showing = true;
            if (!beacon && !TryGetComponent(out beacon))
            {
                beacon = gameObject.AddComponent<QuestBeacon>();
                createdBeacon = true;
            }
            beacon.Show(target);
        }

        public void Hide()
        {
            showing = false;
            if (beacon) beacon.Hide();
        }

        private void OnGUI()
        {
            if (!showing || !target) return;
            Camera camera = view ? view : Camera.main;
            if (!camera) return;

            // ForestQuest usa la box della skin corrente. Abilitiamo solo il ritorno a capo
            // per le indicazioni lunghe, come quella del taglialegna.
            if (box == null || skin != GUI.skin)
            {
                skin = GUI.skin;
                box = new GUIStyle(skin.box) { wordWrap = true };
            }

            Vector3 point = camera.WorldToScreenPoint(target.position + Vector3.up * 2.3f);
            int metres = Mathf.CeilToInt(Vector3.Distance(camera.transform.position, target.position));
            string text = caption + " - " + metres + " m";

            if (point.z <= 0f)
            {
                // Stesso spazio dell'avviso della foresta, con destinazione e distanza.
                float w = Mathf.Min(320f, Screen.width);
                float h = Mathf.Min(35f, Screen.height);
                float y = Mathf.Min(90f, Screen.height - h);
                GUI.Box(new Rect((Screen.width - w) * .5f, y, w, h), "Turn around - " + text, box);
                return;
            }

            float width = Mathf.Min(200f, Screen.width);
            float height = Mathf.Min(40f, Screen.height);
            float freeX = Screen.width - width;
            float freeY = Screen.height - height;
            float side = Mathf.Min(10f, freeX * .5f);
            float top = Mathf.Min(75f, freeY * .5f);
            float bottom = Mathf.Min(95f, freeY - top);
            float left = Mathf.Clamp(point.x - width * .5f, side, freeX - side);
            float upper = Mathf.Clamp(Screen.height - point.y - height * .5f, top, freeY - bottom);
            GUI.Box(new Rect(left, upper, width, height), text, box);
        }

        private void OnDisable() => Hide();

        private void OnDestroy()
        {
            if (createdBeacon && beacon) Destroy(beacon);
        }
    }
}
