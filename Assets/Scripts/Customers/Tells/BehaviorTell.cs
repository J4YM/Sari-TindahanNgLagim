using UnityEngine;
using UnityEngine.Rendering;

namespace Tindahan.Customers
{
    /// <summary>
    /// Tells you notice with your own eyes and ears, no tool needed. Chosen by the TellSO name:
    ///   WalksBackward   the customer shuffles in facing away from the window
    ///   NoFootsteps     the customer walks in without any footstep sound
    ///   CigarSmoke      now and then a short puff of grey smoke curls up from the face (Kapre)
    ///   WaistSeam       a cloth belt / seam shows at the waist
    ///   (Bloodshot eyes is only a red herring in the notes; floating red dots looked wrong, so it has no visual.)
    /// </summary>
    public class BehaviorTell : TellEffect
    {
        public override void ApplyPassive(int subtlety)
        {
            string n = Tell.name;
            if (n.Contains("WalksBackward")) Customer.WalksBackward = true;
            else if (n.Contains("NoFootsteps")) Customer.NoShoeSound = true;
            else if (n.Contains("CigarSmoke")) AddSmoke();
            else if (n.Contains("WaistSeam")) AddBelt();
        }

        // Grey puffs that drift up and fade, from about chin height. 20 particles: cheap on phones.
        private void AddSmoke()
        {
            var go = new GameObject("CigarSmoke");
            go.transform.SetParent(Customer.transform, false);
            go.transform.position = Customer.HeadPosition() + Vector3.down * 0.12f;
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);   // emit upward

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 2.2f; main.startSpeed = 0.25f; main.startSize = 0.12f;
            main.startColor = new Color(0.75f, 0.75f, 0.75f, 0.35f);
            main.maxParticles = 20; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission; emission.rateOverTime = 0f;   // nothing on its own: see Puff
            var shape = ps.shape; shape.angle = 12f; shape.radius = 0.03f;
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 4f));
            var fade = ps.colorOverLifetime; fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                             new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Mesh;
            pr.mesh = SphereMesh();
            pr.sharedMaterial = Resources.Load<Material>("SmokePuff");   // made by the scene builder
            pr.shadowCastingMode = ShadowCastingMode.Off;

            if (Application.isPlaying) StartCoroutine(Puff(ps));
        }

        // A smoker's rhythm, so it is a clue to catch and not a chimney: a short draw of smoke a few seconds
        // after arriving, then a long pause before the next one.
        private System.Collections.IEnumerator Puff(ParticleSystem smoke)
        {
            yield return new WaitForSeconds(Random.Range(3f, 5f));
            while (smoke != null)
            {
                for (int i = 0; i < 5; i++)
                {
                    smoke.Emit(1);
                    yield return new WaitForSeconds(0.18f);
                }
                yield return new WaitForSeconds(Random.Range(9f, 15f));
            }
        }

        // A small cloth knot with two hanging tails, tied at the waist on the side facing Berto.
        // (A full ring looked like a hula hoop on wide models, so this stays small.)
        private void AddBelt()
        {
            Bounds b = BodyBounds();
            Camera cam = Camera.main;
            Vector3 toCam = cam != null ? cam.transform.position - b.center : Vector3.back;
            toCam.y = 0f; toCam.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, toCam);
            float front = Mathf.Min(b.extents.x, b.extents.z) * 0.9f;
            Vector3 knot = new Vector3(b.center.x, b.min.y + b.size.y * 0.5f, b.center.z) + toCam * front + right * (b.extents.x * 0.25f);

            Color cloth = new Color(0.5f, 0.08f, 0.08f);
            Piece(PrimitiveType.Sphere, "Knot", knot, new Vector3(0.07f, 0.07f, 0.05f), cloth);
            Piece(PrimitiveType.Cube, "TailA", knot + Vector3.down * 0.09f + right * 0.015f, new Vector3(0.035f, 0.16f, 0.01f), cloth);
            Piece(PrimitiveType.Cube, "TailB", knot + Vector3.down * 0.08f - right * 0.025f, new Vector3(0.03f, 0.13f, 0.01f), cloth);
        }

        private void Piece(PrimitiveType type, string name, Vector3 worldPos, Vector3 scale, Color color)
        {
            GameObject p = GameObject.CreatePrimitive(type);
            Destroy(p.GetComponent<Collider>());
            p.name = name;
            p.transform.SetParent(Customer.transform, true);
            p.transform.position = worldPos;
            p.transform.localScale = scale;
            RendererTint.SetColor(p.GetComponent<Renderer>(), color);
            p.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private Bounds BodyBounds()
        {
            Renderer[] rs = Customer.GetComponentsInChildren<Renderer>();
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        private static Mesh SphereMesh()
        {
            GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Mesh mesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);
            return mesh;
        }
    }
}
