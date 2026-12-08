using System;
using System.Collections.Generic;
using Level02.BridgeMission;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Valle.Noah.Editor
{
    internal static class VestiNoah
    {
        private const string Menu = "Tools/Level 02/Noah/Applica aspetto anziano";
        private const string Azione = "Vesti Noah";
        private const string IdVolto = "282b581be5074d59957af70a05ec627d";
        private const string IdBastone = "4de58da9c7f94d12901b2f0b6f4a72e8";
        private const string IdMateriale = "93845c86933a441db16d92c58cc366ae";

        [MenuItem(Menu, true)]
        private static bool Disponibile() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Menu)]
        private static void Applica()
        {
            if (PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                EditorUtility.DisplayDialog(Azione, "Premi la freccia in alto a sinistra nella Hierarchy per tornare a scene2, poi scegli di nuovo il comando.", "OK");
                return;
            }

            Scene scena = SceneManager.GetActiveScene();
            BridgeQuestController quest = null;
            foreach (GameObject radice in scena.GetRootGameObjects())
            {
                foreach (BridgeQuestController q in radice.GetComponentsInChildren<BridgeQuestController>(true))
                {
                    if (!q.fisher) continue;
                    if (quest && quest.fisher != q.fisher)
                    {
                        EditorUtility.DisplayDialog(Azione, "La scena attiva contiene più missioni del ponte con pescatori diversi.", "OK");
                        return;
                    }
                    quest = q;
                }
            }
            if (!quest)
            {
                EditorUtility.DisplayDialog(Azione, "Apri scene2. Nel componente Bridge Quest Controller deve essere assegnato il campo Fisher.", "OK");
                return;
            }
            Transform noah = quest.fisher;
            if (noah.GetComponent<NoahPescatore>())
            {
                Inquadra(noah);
                Debug.Log("Noah ha già il suo aspetto da pescatore.", noah);
                return;
            }

            Undo.IncrementCurrentGroup();
            int gruppo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(Azione);
            try
            {
                GameObject volto = Carica<GameObject>(IdVolto);
                GameObject legno = Carica<GameObject>(IdBastone);
                Material colore = Carica<Material>(IdMateriale);
                Rig dati = Rig.Leggi(noah);
                Transform testa = dati.testa;
                Transform braccio = dati.ManoDalLato(quest.bridgeInteraction);
                Vector3 su = noah.up;
                Vector3 lato = Vector3.Dot(braccio.position - dati.busto.position, dati.destra) >= 0f
                    ? dati.destra : -dati.destra;
                Bounds mano = dati.Misure(braccio);
                Vector3 presaOsso = braccio.InverseTransformPoint(dati.Mondo(mano.center) + dati.avanti * (mano.size.z * .12f));
                Bounds viso = dati.Viso();
                Quaternion guarda = Quaternion.LookRotation(dati.avanti, su);
                Vector3 fronte = dati.Mondo(new Vector3(viso.center.x, viso.min.y, viso.center.z));
                Transform accessori = CreaPerno("Volto di Noah", testa, fronte, guarda);
                Modello(volto, colore, accessori, viso.size);

                float h = dati.altezza;
                Vector3 centroPiedi = dati.Mondo(dati.piedi.center);
                Vector3 suola = centroPiedi - su * (dati.piedi.extents.y);
                Vector3 presa = suola + su * (.51f * h) + lato * (.237f * h) + dati.avanti * (.11f * h);
                Vector3 punto = suola + lato * (.269f * h) + dati.avanti * (.148f * h);
                punto = Superficie(punto, noah, h);

                Undo.RecordObject(dati.busto, Azione);
                Undo.RecordObject(braccio, Azione);
                dati.busto.rotation = Quaternion.FromToRotation(su, (su + dati.avanti * .117f + lato * .056f).normalized) * dati.busto.rotation;
                braccio.position += presa - braccio.TransformPoint(presaOsso);
                PrefabUtility.RecordPrefabInstancePropertyModifications(dati.busto);
                PrefabUtility.RecordPrefabInstancePropertyModifications(braccio);

                Quaternion orientamento = Quaternion.FromToRotation(-su, (punto - presa).normalized) * guarda;
                Transform bastone = CreaPerno("Bastone di Noah", braccio, presa, orientamento);
                Modello(legno, colore, bastone, Vector3.one * Vector3.Distance(punto, presa));

                NoahPescatore attore = Undo.AddComponent<NoahPescatore>(noah.gameObject);
                Undo.RecordObject(attore, Azione);
                attore.Configura(quest, dati.busto, braccio, bastone, punto, dati.avanti, h);
                EditorUtility.SetDirty(attore);
                PrefabUtility.RecordPrefabInstancePropertyModifications(attore);
                Undo.CollapseUndoOperations(gruppo);
                EditorSceneManager.MarkSceneDirty(scena);
                Inquadra(noah);
                Debug.Log("Aspetto applicato a Noah. Salva la scena per conservarlo.", noah);
            }
            catch (Exception ex)
            {
                Undo.RevertAllDownToGroup(gruppo);
                Debug.LogException(ex, noah);
                EditorUtility.DisplayDialog(Azione, "Installazione annullata. " + ex.Message, "OK");
            }
        }

        private static void Inquadra(Transform personaggio)
        {
            Selection.activeGameObject = personaggio.gameObject;
            if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.FrameSelected();
        }

        private static T Carica<T>(string guid) where T : Object
        {
            T risorsa = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
            if (!risorsa) throw new InvalidOperationException("Importa tutte le voci del pacchetto di Noah.");
            return risorsa;
        }

        private static Vector3 Superficie(Vector3 basePiedi, Transform radice, float altezza)
        {
            Vector3 su = radice.up;
            float scarto = .20f * altezza;
            Vector3 punto = basePiedi;
            foreach (RaycastHit hit in Physics.RaycastAll(basePiedi + su * (.35f * altezza), -su,
                         .70f * altezza, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(radice)) continue;
                float distanza = Mathf.Abs(Vector3.Dot(hit.point - basePiedi, su));
                if (distanza < scarto) { punto = hit.point; scarto = distanza; }
            }
            return punto;
        }

        private static Transform CreaPerno(string nome, Transform osso, Vector3 posizione, Quaternion rotazione)
        {
            GameObject perno = new GameObject(nome);
            Undo.RegisterCreatedObjectUndo(perno, Azione);
            Undo.SetTransformParent(perno.transform, osso, Azione);
            perno.transform.SetPositionAndRotation(posizione, rotazione);
            // Una unità del perno corrisponde a una unità mondo anche nei rig importati in cm.
            Vector3 scala = perno.transform.lossyScale;
            perno.transform.localScale = Vector3.Scale(perno.transform.localScale,
                new Vector3(1f / scala.x, 1f / scala.y, 1f / scala.z));
            return perno.transform;
        }

        private static Transform Segno(Transform modello, string nome)
        {
            foreach (Transform t in modello.GetComponentsInChildren<Transform>(true))
                if (t.name == nome) return t;
            return null;
        }

        private static void Modello(GameObject file, Material materiale, Transform perno, Vector3 misura)
        {
            GameObject taglia = new GameObject("Misura");
            Undo.RegisterCreatedObjectUndo(taglia, Azione);
            Undo.SetTransformParent(taglia.transform, perno, Azione);
            taglia.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            taglia.transform.localScale = misura;

            GameObject oggetto = (GameObject)PrefabUtility.InstantiatePrefab(file, taglia.transform);
            Undo.RegisterCreatedObjectUndo(oggetto, Azione);
            Transform t = oggetto.transform;
            Transform su = Segno(t, "AsseSu"), avanti = Segno(t, "AsseAvanti"), origine = Segno(t, "Origine");
            if (!su || !avanti) throw new InvalidOperationException("Nel modello " + file.name + " mancano i riferimenti di orientamento. Reimporta il pacchetto completo.");
            Vector3 zero = origine ? t.InverseTransformPoint(origine.position) : Vector3.zero;
            Vector3 y = t.InverseTransformPoint(su.position) - zero;
            Vector3 z = t.InverseTransformPoint(avanti.position) - zero;
            Quaternion allinea = Quaternion.Inverse(Quaternion.LookRotation(z, y));
            float unita = y.magnitude;
            if (unita < .00001f) throw new InvalidOperationException("La scala di importazione di " + file.name + " è nulla.");
            t.localRotation = allinea;
            t.localScale = Vector3.one / unita;
            t.localPosition = -(allinea * zero) / unita;
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            foreach (MeshRenderer renderer in oggetto.GetComponentsInChildren<MeshRenderer>(true))
            {
                renderer.sharedMaterial = materiale;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
        }

        // Le misure sono lette una sola volta in Editor dalla mesh nella sua posa effettiva.
        private sealed class Rig
        {
            internal Transform radice, testa, busto, sx, dx;
            internal Vector3 destra, avanti;
            internal Bounds piedi;
            internal float altezza;
            private Transform piedeSx, piedeDx;
            private readonly Dictionary<Transform, List<Vector3>> gruppi = new Dictionary<Transform, List<Vector3>>();
            private readonly List<Vector3> tutti = new List<Vector3>();

            internal Vector3 Mondo(Vector3 punto) =>
                radice.position + destra * punto.x + radice.up * punto.y + avanti * punto.z;

            private Vector3 Assi(Vector3 mondo)
            {
                Vector3 d = mondo - radice.position;
                return new Vector3(Vector3.Dot(d, destra), Vector3.Dot(d, radice.up), Vector3.Dot(d, avanti));
            }

            internal Transform ManoDalLato(Transform ponte) =>
                !ponte || Vector3.Dot(ponte.position - busto.position, dx.position - sx.position) >= 0f ? dx : sx;

            internal static Rig Leggi(Transform radice)
            {
                foreach (SkinnedMeshRenderer pelle in radice.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (!pelle.sharedMesh) continue;
                    Transform[] ossa = pelle.bones;
                    var r = new Rig { radice = radice };
                    r.testa = Osso(ossa, "Head"); r.busto = Osso(ossa, "Spine00");
                    r.sx = Osso(ossa, "Arm_L"); r.dx = Osso(ossa, "Arm_R");
                    r.piedeSx = Osso(ossa, "Foot_L"); r.piedeDx = Osso(ossa, "Foot_R");
                    if (!r.testa || !r.busto || !r.sx || !r.dx || !r.piedeSx || !r.piedeDx) continue;
                    r.destra = Vector3.ProjectOnPlane(r.dx.position - r.sx.position, radice.up).normalized;
                    r.avanti = Vector3.Cross(r.destra, radice.up).normalized;
                    r.CaricaVertici(pelle, ossa);
                    r.piedi = r.Misure(r.piedeDx); r.piedi.Encapsulate(r.Misure(r.piedeSx));
                    Vector3 caviglie = (r.piedeSx.position + r.piedeDx.position) * .5f;
                    if (Vector3.Dot(r.Mondo(r.piedi.center) - caviglie, r.avanti) < -.01f * Vector3.Distance(r.testa.position, caviglie))
                    {
                        r.destra = -r.destra; r.avanti = -r.avanti;
                        r.piedi = r.Misure(r.piedeDx); r.piedi.Encapsulate(r.Misure(r.piedeSx));
                    }
                    r.altezza = r.Misure(r.testa).max.y - r.piedi.min.y;
                    if (r.altezza <= .001f) throw new InvalidOperationException("Altezza del personaggio non valida.");
                    return r;
                }
                throw new InvalidOperationException("Il pescatore assegnato deve contenere la mesh animata di NPC_02 con Head, Spine00, Arm_L/R e Foot_L/R.");
            }

            private static Transform Osso(Transform[] ossa, string nome) =>
                Array.Find(ossa, t => t && t.name == nome);

            private void CaricaVertici(SkinnedMeshRenderer pelle, Transform[] ossa)
            {
                Mesh copia = new Mesh();
                try
                {
                    pelle.BakeMesh(copia, false);
                    Vector3[] punti = copia.vertices;
                    bool inScalaMondo = VerticiGiaScalati(pelle.transform, punti);
                    BoneWeight[] pesi = null;
                    try { pesi = pelle.sharedMesh.boneWeights; }
                    catch (UnityException) { /* La stima geometrica copre i modelli con pesi non accessibili. */ }
                    for (int i = 0; i < punti.Length; i++)
                    {
                        Vector3 p = inScalaMondo ? pelle.transform.position + pelle.transform.TransformDirection(punti[i])
                                                  : pelle.transform.TransformPoint(punti[i]);
                        tutti.Add(p);
                        if (pesi == null || pesi.Length != punti.Length) continue;
                        int k = pesi[i].boneIndex0;
                        if (pesi[i].weight0 < .5f || k < 0 || k >= ossa.Length || !ossa[k]) continue;
                        if (!gruppi.TryGetValue(ossa[k], out var gruppo))
                            gruppi.Add(ossa[k], gruppo = new List<Vector3>());
                        gruppo.Add(p);
                    }
                }
                finally { Object.DestroyImmediate(copia); }
            }

            private bool VerticiGiaScalati(Transform pelle, Vector3[] punti)
            {
                // Alcuni FBX nascondono una conversione cm/m nel Transform del renderer.
                // Il confronto con la distanza testa-caviglie evita di applicarla due volte.
                if (punti.Length == 0) throw new InvalidOperationException("La mesh del pescatore è vuota.");
                Vector3 su = radice.up;
                float previsto = 1.22f * Mathf.Abs(Vector3.Dot(testa.position - piedeDx.position, su));
                float minA = float.PositiveInfinity, minB = float.PositiveInfinity;
                float maxA = float.NegativeInfinity, maxB = float.NegativeInfinity;
                foreach (Vector3 v in punti)
                {
                    float a = Vector3.Dot(pelle.TransformVector(v), su);
                    float b = Vector3.Dot(pelle.TransformDirection(v), su);
                    minA = Mathf.Min(minA, a); maxA = Mathf.Max(maxA, a);
                    minB = Mathf.Min(minB, b); maxB = Mathf.Max(maxB, b);
                }
                if (previsto < .00001f || maxA <= minA || maxB <= minB) return false;
                return Mathf.Abs(Mathf.Log((maxB-minB)/previsto)) + .08f < Mathf.Abs(Mathf.Log((maxA-minA)/previsto));
            }

            private List<Vector3> Punti(Transform osso)
            {
                if (gruppi.TryGetValue(osso, out var presenti) && presenti.Count >= 4) return presenti;
                float h = Vector3.Distance(testa.position, piedeDx.position);
                Vector3 pivot = Assi(osso.position);
                List<Vector3> vicini = tutti.FindAll(v => {
                    Vector3 p = Assi(v);
                    if (osso == testa) return p.y >= pivot.y - .035f * h;
                    if (osso == piedeDx || osso == piedeSx)
                        return p.y <= pivot.y + .12f * h && Mathf.Abs(p.x - pivot.x) < .17f * h;
                    return Mathf.Abs(p.x-pivot.x) < .15f*h && Mathf.Abs(p.y-pivot.y) < .16f*h && Mathf.Abs(p.z-pivot.z)<.22f*h;
                });
                if (vicini.Count < 4) throw new InvalidOperationException("Impossibile misurare l'osso " + osso.name + ".");
                return vicini;
            }

            internal Bounds Misure(Transform osso)
            {
                var punti = Punti(osso);
                Bounds b = new Bounds(Assi(punti[0]), Vector3.zero);
                foreach (var p in punti) b.Encapsulate(Assi(p));
                return b;
            }

            internal Bounds Viso()
            {
                Bounds testaIntera = Misure(testa);
                Vector3 min = testaIntera.min, max = testaIntera.max, size = testaIntera.size;
                float guancia = 0f;
                var fronte = new List<float>();
                foreach (Vector3 w in Punti(testa))
                {
                    Vector3 p = Assi(w);
                    float y = (p.y - min.y) / size.y;
                    if (y < .28f || y > .84f || p.z < testaIntera.center.z + .12f * size.z) continue;
                    float x = Mathf.Abs(p.x - testaIntera.center.x);
                    guancia = Mathf.Max(guancia, x);
                    if (x > .075f * size.x && x < .39f * size.x) fronte.Add(p.z);
                }
                fronte.Sort();
                float davanti = fronte.Count >= 3 ? fronte[fronte.Count/2] : max.z - .06f * size.z;
                float larghezza = Mathf.Clamp(guancia * 2f, .84f * size.x, size.x);
                float profondita = Mathf.Max(davanti - min.z, .75f * size.z);
                return new Bounds(new Vector3(testaIntera.center.x, testaIntera.center.y, davanti - profondita * .5f),
                                  new Vector3(larghezza, size.y, profondita));
            }
        }
    }
}
