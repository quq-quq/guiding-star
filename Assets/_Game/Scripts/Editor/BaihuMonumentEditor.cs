using System.Collections;
using System.Linq;
using ShadowTan.Gameplay.Autumn;
using TanShadow.Autumn;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(BaihuMonument))]
public sealed class BaihuMonumentEditor : Editor
{
    Coroutine previewFall;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Monument VFX Preview", EditorStyles.boldLabel);

        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox("Enter Play Mode to preview the monument on the arena.", MessageType.Info);
            return;
        }

        var monument = (BaihuMonument)target;
        var fx = monument.gameObject.scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<AutumnMonumentFx>(true))
            .FirstOrDefault();
        if (!fx || !monument.shaftCollider)
        {
            EditorGUILayout.HelpBox("The scene needs an Autumn Monument Fx component and a shaft collider.", MessageType.Warning);
            return;
        }

        EditorGUILayout.HelpBox("Preview uses the live monument. Reset it before starting the fight.", MessageType.Info);
        using (new EditorGUI.DisabledScope(previewFall != null || monument.HasFallen))
        {
            if (GUILayout.Button("Preview Impact"))
            {
                Vector3 point = ContactPoint(monument);
                monument.PlayImpactShake(point);
                fx.Hit(point);
            }
            if (GUILayout.Button("Advance Damage Stage") && monument.Hits < monument.stages)
            {
                Vector3 point = ContactPoint(monument);
                monument.ApplyHit(point);
                fx.Hit(point);
            }
            if (GUILayout.Button("Preview Fall"))
                previewFall = monument.StartCoroutine(Fall(monument, fx));
        }

        if (GUILayout.Button("Reset Preview"))
        {
            if (previewFall != null)
                monument.StopCoroutine(previewFall);
            previewFall = null;
            monument.ResetMonument();
            fx.ClearVolume();
            var properties = new SerializedObject(fx);
            foreach (string field in new[] { "impactDust", "shards" })
                if (properties.FindProperty(field).objectReferenceValue is ParticleSystem particles)
                    particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    static Vector3 ContactPoint(BaihuMonument monument)
    {
        Physics.SyncTransforms();
        var camera = Camera.main;
        var from = camera ? camera.transform.position : monument.transform.position - monument.transform.forward * 8f;
        return monument.BasePointToward(from);
    }

    IEnumerator Fall(BaihuMonument monument, AutumnMonumentFx fx)
    {
        Vector3 contact = ContactPoint(monument);
        while (monument.Hits < monument.stages)
            monument.ApplyHit(contact);

        Physics.SyncTransforms();
        monument.BeginFall(contact);
        const float duration = 1.3f;
        for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
        {
            monument.SetFall(time / duration);
            yield return null;
        }

        monument.SetFall(1f);
        fx.MonumentLanded(contact);
        previewFall = null;
        Repaint();
    }
}
