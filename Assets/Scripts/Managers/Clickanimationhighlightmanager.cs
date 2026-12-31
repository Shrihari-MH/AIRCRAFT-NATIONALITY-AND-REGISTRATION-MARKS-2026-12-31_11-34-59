using System;
using System.Collections.Generic;
using UnityEngine;

public class ClickShowHideHighlightOnTap : MonoBehaviour
{
    // ==========================================================
    // MULTIPLE HIGHLIGHTS
    // ==========================================================

    [Serializable]
    public class HighlightEntry
    {
        [Header("Page Restriction")]
        public int pageIndex = 0;

        [Header("Target Object")]
        public GameObject targetObject;

        [Header("Highlight Material")]
        public Material highlightMaterial;

        // Runtime state
        [HideInInspector]
        public bool highlightVisible = false;
    }


    // ==========================================================
    // INSPECTOR LIST
    // ==========================================================

    [Header("Multiple Highlight Settings")]
    [SerializeField]
    private List<HighlightEntry> highlights =
        new List<HighlightEntry>();


    // ==========================================================
    // UNITY
    // ==========================================================

    private void Awake()
    {
        // Automatically use this GameObject if Target Object
        // is not assigned.
        foreach (HighlightEntry entry in highlights)
        {
            if (entry == null)
                continue;

            if (entry.targetObject == null)
                entry.targetObject = gameObject;
        }
    }


    private void OnEnable()
    {
        PageNavigationController.OnPageChanged += HandlePageChanged;
    }


    private void OnDisable()
    {
        PageNavigationController.OnPageChanged -= HandlePageChanged;

        RemoveAllHighlights();
    }


    private void Start()
    {
        HandlePageChanged(PageNavigationController.CurrentIndex);
    }


    // ==========================================================
    // PAGE CHANGE
    // ==========================================================

    private void HandlePageChanged(int currentPage)
    {
        // First remove ALL highlights
        RemoveAllHighlights();

        // Then show only the highlights belonging
        // to the current page
        foreach (HighlightEntry entry in highlights)
        {
            if (entry == null)
                continue;

            if (entry.pageIndex == currentPage)
            {
                ShowHighlight(entry);
            }
        }
    }


    // ==========================================================
    // TAP / CLICK
    // ==========================================================

    private void OnMouseDown()
    {
        // Get current page
        int currentPage = PageNavigationController.CurrentIndex;

        // Only hide highlight(s) belonging to current page
        foreach (HighlightEntry entry in highlights)
        {
            if (entry == null)
                continue;

            if (entry.pageIndex != currentPage)
                continue;

            if (entry.highlightVisible)
            {
                RemoveHighlight(entry);
            }
        }
    }


    // ==========================================================
    // SHOW HIGHLIGHT
    // ==========================================================

    private void ShowHighlight(HighlightEntry entry)
    {
        if (entry == null)
            return;

        if (entry.targetObject == null)
            return;

        if (entry.highlightMaterial == null)
            return;

        // Don't add again
        if (entry.highlightVisible)
            return;

        Renderer[] renderers =
            entry.targetObject.GetComponentsInChildren<Renderer>(true);

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null)
                continue;

            if (renderer is MeshRenderer ||
                renderer is SkinnedMeshRenderer)
            {
                AddHighlightMaterial(
                    renderer,
                    entry.highlightMaterial
                );
            }
        }

        entry.highlightVisible = true;
    }


    // ==========================================================
    // REMOVE HIGHLIGHT
    // ==========================================================

    private void RemoveHighlight(HighlightEntry entry)
    {
        if (entry == null)
            return;

        if (entry.targetObject == null)
        {
            entry.highlightVisible = false;
            return;
        }

        Renderer[] renderers =
            entry.targetObject.GetComponentsInChildren<Renderer>(true);

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null)
                continue;

            if (renderer is MeshRenderer ||
                renderer is SkinnedMeshRenderer)
            {
                RemoveHighlightMaterial(
                    renderer,
                    entry.highlightMaterial
                );
            }
        }

        entry.highlightVisible = false;
    }


    // ==========================================================
    // REMOVE ALL HIGHLIGHTS
    // ==========================================================

    private void RemoveAllHighlights()
    {
        foreach (HighlightEntry entry in highlights)
        {
            if (entry == null)
                continue;

            if (entry.highlightVisible)
            {
                RemoveHighlight(entry);
            }
        }
    }


    // ==========================================================
    // ADD MATERIAL
    // ==========================================================

    private void AddHighlightMaterial(
        Renderer renderer,
        Material highlightMaterial)
    {
        if (renderer == null || highlightMaterial == null)
            return;

        Material[] materials = renderer.sharedMaterials;

        // Check if highlight material already exists
        foreach (Material material in materials)
        {
            if (material == highlightMaterial)
                return;
        }

        List<Material> newMaterials =
            new List<Material>(materials);

        newMaterials.Add(highlightMaterial);

        renderer.sharedMaterials =
            newMaterials.ToArray();
    }


    // ==========================================================
    // REMOVE MATERIAL
    // ==========================================================

    private void RemoveHighlightMaterial(
        Renderer renderer,
        Material highlightMaterial)
    {
        if (renderer == null || highlightMaterial == null)
            return;

        Material[] materials = renderer.sharedMaterials;

        List<Material> newMaterials =
            new List<Material>();

        foreach (Material material in materials)
        {
            // Remove ONLY this highlight material
            if (material != highlightMaterial)
            {
                newMaterials.Add(material);
            }
        }

        renderer.sharedMaterials =
            newMaterials.ToArray();
    }
}