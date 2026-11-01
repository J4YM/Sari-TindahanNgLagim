using UnityEngine;
using UnityEngine.Rendering;

namespace Tindahan.Customers
{
    /// <summary>
    /// Shadow tells, shown when the player flicks the bulb.
    ///   "NoShadow" tells (Tiyanak): the body stops casting a shadow.
    ///   Other shadow tells (Sigbin's dog head, Tikbalang's hooves): an extra shadow-only shape appears.
    /// The kind is chosen from the TellSO asset name, e.g. "Tell_NoShadow".
    /// </summary>
    public class ShadowTell : TellEffect
    {
        protected override void OnRevealed()
        {
            if (Tell.name.Contains("NoShadow"))
            {
                foreach (Renderer r in Customer.GetComponentsInChildren<Renderer>())
                    r.shadowCastingMode = ShadowCastingMode.Off;
            }
            else
            {
                AddWrongShadow();
            }
        }

        // A sphere that only exists in shadows: you see a lump on the floor but no object.
        private void AddWrongShadow()
        {
            GameObject lump = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lump.name = "WrongShadow";
            Collider col = lump.GetComponent<Collider>();
            if (Application.isPlaying) Destroy(col); else DestroyImmediate(col);
            lump.transform.SetParent(Customer.transform, false);
            lump.transform.localPosition = new Vector3(0f, 1.9f, -0.5f);
            lump.transform.localScale = new Vector3(0.5f, 0.35f, 0.9f);
            lump.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }
    }
}
