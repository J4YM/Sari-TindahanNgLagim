using System.Collections.Generic;
using Tindahan.Data;
using Tindahan.Register;
using UnityEngine;

namespace Tindahan.Customers
{
    /// <summary>
    /// Builds a Customer from a template: body, order, payment and tells.
    /// It refuses to build a customer that breaks the fairness rules.
    /// Uses a plain capsule when the archetype has no model yet, so the game is playable without art.
    /// </summary>
    public static class CustomerFactory
    {
        // How much taller a tall Kapre looks. Much more than this and the face rises out of the window's opening.
        private const float TallKapreScale = 1.18f;

        /// <summary>Returns null (and logs why) if the template is unfair or no order can be made.</summary>
        public static Customer Create(CustomerTemplateSO template, NightSO night, ContentDatabase db,
                                      ICollection<TellSO> taught, System.Random rng, Vector3 position,
                                      Quaternion? facing = null)
        {
            if (!FairnessRules.IsTemplateFair(template, taught, out string reason))
            {
                Debug.LogWarning("CustomerFactory skipped an unfair customer: " + reason);
                return null;
            }

            Order order = OrderGenerator.Generate(night, template, db.products, rng);
            if (order == null)
            {
                Debug.LogWarning("CustomerFactory: no products available on night " + night.nightNo);
                return null;
            }
            MoneyTray tendered = OrderGenerator.BuildPayment(order.TotalDue, template, db.denominations, rng);

            GameObject body = CreateBody(template);
            // A Kapre cannot always hide its size: half the time its human disguise stands noticeably tall.
            // (Before the tells are added, so the smoke starts at the taller head.)
            if (template.IsMonster && template.creature.name.Contains("Kapre") && rng.Next(2) == 0)
                body.transform.localScale *= TallKapreScale;
            body.transform.position = position;
            // Face the grille window. The spawn point says which way that is; without one, face the camera.
            if (facing.HasValue) body.transform.rotation = facing.Value;
            else FacePlayer(body.transform);
            var customer = body.AddComponent<Customer>();
            customer.Init(template, night, order, tendered);

            // A monster gets its creature's tells. A human gets at most one harmless red herring.
            if (template.IsMonster)
            {
                foreach (CreatureTell ct in template.creature.tells)
                    if (ct.tell != null) AddTell(customer, ct.tell);
            }
            else if (template.redHerringTell != null)
            {
                AddTell(customer, template.redHerringTell);
            }
            return customer;
        }

        // Picks the right tell component from the tell's detect tool and type.
        private static void AddTell(Customer customer, TellSO tell)
        {
            TellEffect effect;
            switch (tell.detectTool)
            {
                case DetectTool.Mirror: effect = customer.gameObject.AddComponent<MirrorTell>(); break;
                case DetectTool.Shadow: effect = customer.gameObject.AddComponent<ShadowTell>(); break;
                case DetectTool.Flashlight: effect = customer.gameObject.AddComponent<FlashlightEyesTell>(); break;
                case DetectTool.Salt:
                case DetectTool.Garlic: effect = customer.gameObject.AddComponent<CounterFlinchTell>(); break;
                case DetectTool.MoneyCheck: effect = customer.gameObject.AddComponent<MoneyTell>(); break;
                default:
                    bool audioByName = tell.name.Contains("HoofSteps") || tell.name.Contains("TikTik") || tell.name.Contains("BabyCry");
                    bool behaviorByName = tell.name.Contains("WalksBackward") || tell.name.Contains("NoFootsteps") || tell.name.Contains("CigarSmoke")
                                          || tell.name.Contains("WaistSeam") || tell.name.Contains("BloodshotEyes");
                    if (behaviorByName) effect = customer.gameObject.AddComponent<BehaviorTell>();
                    else
                    effect = (tell.tellType == TellType.Audio || audioByName)
                        ? (TellEffect)customer.gameObject.AddComponent<AudioTell>()
                        : customer.gameObject.AddComponent<GenericTell>();
                    break;
            }
            effect.Setup(tell, customer);
            effect.ApplyPassive(tell.subtlety);
            customer.AddTell(effect);
        }

        /// <summary>
        /// Turns the customer to face the player's camera (the grille), flat on the ground.
        /// glTF models face +Z, so LookRotation toward the camera puts their front toward the player.
        /// </summary>
        private static void FacePlayer(Transform body)
        {
            Camera cam = Camera.main;
            // No camera yet: assume the player stands at the origin looking along +Z, so face back toward -Z.
            Vector3 toPlayer = cam != null ? cam.transform.position - body.position : Vector3.back;
            toPlayer.y = 0f;   // never tilt up or down
            if (toPlayer.sqrMagnitude > 0.001f)
                body.rotation = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
        }

        private static GameObject CreateBody(CustomerTemplateSO template)
        {
            ArchetypeSO archetype = template.archetype;
            if (archetype != null && archetype.model != null)
                return ModelFitter.Fit(archetype.model, "Customer_" + template.displayName,
                                       ModelFitter.HeightFor(archetype.ageGroup), ModelFitter.LiftFor(archetype.ageGroup));

            // Placeholder: a coloured capsule. The colour comes from the archetype name so each look is distinct.
            var root = new GameObject("Customer_" + template.displayName);
            GameObject capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = "Body";
            Collider col = capsule.GetComponent<Collider>();
            if (Application.isPlaying) Object.Destroy(col); else Object.DestroyImmediate(col);
            capsule.transform.SetParent(root.transform, false);
            capsule.transform.localPosition = new Vector3(0f, 1f, 0f);

            string key = archetype != null ? archetype.archetypeName : template.displayName;
            float hue = (Mathf.Abs((key ?? "").GetHashCode()) % 100) / 100f;
            RendererTint.SetColor(capsule.GetComponent<Renderer>(), Color.HSVToRGB(hue, 0.45f, 0.85f));
            return root;
        }
    }
}
