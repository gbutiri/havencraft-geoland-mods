// MineLook: what a mine looks like (released in Geoland.Mines 0.2.1; seen in the game by the author on HavenCraft Alpha 7.0.6, 2026-12-18).
//
// A mine shows as a hole with decorative rocks around it, and the rock that
// gets mined (the one that grows back) sits in the middle; a copper mine has small copper-ore
// rocks around its hole, a stone mine stone ones.
//
// How it is made. Everything is put together in memory from the game's own models, by name,
// while the game runs; nothing of the developer's is in this plugin's files, and nothing is
// saved. On the stake's model (a clone that belongs to that one stake, never the prefab):
// - the stake itself (the child "sm_fieldTree") is hidden; the click box is built by the game
//   apart from the model, so the stake can still be clicked;
// - the hole is a decal projector of our own, using the game's round shadow decal material
//   ("mat_shadowDecal_round"), found among the materials already loaded;
// - the ring is small copies of a rock model, loaded the way the game loads a model
//   (WorldObjectRepresentation.TryGetRepresentationTemplate, a plain Resources.Load). Each rock
//   model carries a live physics collider (a child named "..._Collision"); every collider of a
//   copy is removed, so the copies are only looks.
// All of it hangs under one child, "GeolandMineLook", so it goes when the model goes and is
// taken away whole when the stake stops being a mine. The copies do not turn white in winter:
// the game's season look acts on world objects only.
using System;
using Geoland.Shared;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Geoland.Mines;

internal static class MineLook
{
    private const string StakeModelPart = "sm_fieldTree";
    private const string LookName = "GeolandMineLook";
    private const string HoleMaterialName = "mat_shadowDecal_round";

    // The ring: how many rocks, how far from the middle, and how big each copy is.
    private const int RingRocks = 12;
    private const float RingRadius = 1.5f;
    private const float HoleSize = 2.6f;

    private static Material holeMaterial;
    private static bool holeMissingLogged;

    /// <summary>Gives a stake's model the look of a mine, with a ring of copies of the named rock.</summary>
    /// <param name="ringRock">The rock whose model rings the hole; null leaves the ring out.</param>
    /// <param name="rockScale">How big each copy is, against the rock's own size.</param>
    /// <param name="seed">Places and turns the rocks the same way each time for one stake.</param>
    internal static bool Apply(GameObject model, WorldObjectDescription ringRock, float rockScale, int seed)
    {
        Transform stakePart = model.transform.Find(StakeModelPart);
        if (stakePart == null) return false;

        // The middle of the stake as it is drawn, so the hole lies where the stake stood.
        Vector3 middle = Vector3.zero;
        if (stakePart.gameObject.activeSelf)
        {
            Renderer[] renderers = stakePart.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                middle = model.transform.InverseTransformPoint(bounds.center);
                middle.y = 0f;
            }
        }
        else
        {
            Transform old = model.transform.Find(LookName);
            if (old != null) middle = old.localPosition;
        }

        Remove(model, false);
        stakePart.gameObject.SetActive(false);

        var look = new GameObject(LookName);
        look.transform.SetParent(model.transform, false);
        look.transform.localPosition = middle;

        AddHole(look.transform);
        if (ringRock != null) AddRing(look.transform, ringRock, rockScale, seed);
        return true;
    }

    /// <summary>Takes the look of a mine away, and shows the stake again if asked.</summary>
    internal static void Remove(GameObject model, bool showStake)
    {
        Transform old = model.transform.Find(LookName);
        if (old != null)
        {
            // Renamed and unhooked at once: Destroy only acts at the end of the frame.
            old.name = LookName + "Gone";
            old.SetParent(null, false);
            old.gameObject.SetActive(false);
            Object.Destroy(old.gameObject);
        }
        if (showStake)
        {
            Transform stakePart = model.transform.Find(StakeModelPart);
            if (stakePart != null) stakePart.gameObject.SetActive(true);
        }
    }

    private static void AddHole(Transform look)
    {
        // Looked for again while it is missing: the material is loaded only with what uses it.
        if (holeMaterial == null)
        {
            foreach (Material material in Resources.FindObjectsOfTypeAll<Material>())
            {
                if (material.name == HoleMaterialName) { holeMaterial = material; break; }
            }
        }
        if (holeMaterial == null)
        {
            if (!holeMissingLogged)
            {
                holeMissingLogged = true;
                GameHook.Log.LogWarning("The material " + HoleMaterialName + " is not loaded; mines have no hole.");
            }
            return;
        }

        // A projector a little above the ground, looking straight down.
        var hole = new GameObject("Hole");
        hole.transform.SetParent(look, false);
        hole.transform.localPosition = new Vector3(0f, 1f, 0f);
        hole.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        DecalProjector projector = hole.AddComponent<DecalProjector>();
        projector.material = holeMaterial;
        projector.size = new Vector3(HoleSize, HoleSize, 3f);
        projector.pivot = new Vector3(0f, 0f, 1.5f);
        projector.fadeFactor = 1f;
        // The ground is drawn on rendering layer 2; the game's own decals use that mask and layer 9.
        projector.renderingLayerMask = 2u;
        hole.layer = 9;
    }

    private static void AddRing(Transform look, WorldObjectDescription ringRock, float rockScale, int seed)
    {
        GameObject template = WorldObjectRepresentation.TryGetRepresentationTemplate(ringRock, "");
        if (template == null) return;
        var dice = new System.Random(seed);
        for (int i = 0; i < RingRocks; i++)
        {
            float angle = (i + (float)dice.NextDouble() * 0.4f) * Mathf.PI * 2f / RingRocks;
            float radius = RingRadius + ((float)dice.NextDouble() - 0.5f) * 0.4f;
            GameObject rock = Object.Instantiate(template, look, false);
            rock.name = "Rock" + i;
            // The fix the game gives every model it copies, so the copies are lit like the real rocks.
            foreach (Renderer renderer in rock.GetComponentsInChildren<Renderer>(true))
            {
                renderer.renderingLayerMask = LightLayers.FixColdPrefabRenderingLayerMask(renderer.renderingLayerMask);
            }
            foreach (Collider collider in rock.GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = false;
                Object.Destroy(collider);
            }
            rock.transform.localPosition = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            rock.transform.localRotation = Quaternion.Euler(0f, (float)dice.NextDouble() * 360f, 0f);
            rock.transform.localScale = Vector3.one * rockScale * (0.8f + (float)dice.NextDouble() * 0.4f);
        }
    }
}
