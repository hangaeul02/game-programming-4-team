using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class GameSoundSetup
{
    [MenuItem("Tools/Set Up Game Sounds")]
    private static void SetUp()
    {
        GameObject selected = Selection.activeGameObject;
        GameManager manager = selected != null
            ? selected.GetComponent<GameManager>()
            : null;

        if (manager == null || !manager.gameObject.scene.IsValid())
        {
            EditorUtility.DisplayDialog(
                "Game sounds", "Select GameManager in the Hierarchy first.", "OK");
            return;
        }

        const string folder = "Assets/Audio/SantaDelivery";
        Directory.CreateDirectory(folder);

        var settings = new SerializedObject(manager);
        AddClip(settings, "correctDeliverySound", folder + "/CorrectDelivery.wav",
            new float[] { 660, 880 }, 0.09f, 0.28f);
        AddClip(settings, "wrongDeliverySound", folder + "/WrongDelivery.wav",
            new float[] { 310, 220 }, 0.12f, 0.23f);
        AddClip(settings, "bonusBellSound", folder + "/BonusBell.wav",
            new float[] { 784, 988, 1175 }, 0.11f, 0.65f);

        settings.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        Debug.Log("Game sounds ready. Save the scene with Ctrl+S.", manager);
    }

    private static void AddClip(SerializedObject settings, string field,
        string path, float[] notes, float spacing, float tail)
    {
        var slot = settings.FindProperty(field);
        if (slot.objectReferenceValue != null) return;

        if (!File.Exists(path))
            WriteSound(path, notes, spacing, tail);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        slot.objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    private static void WriteSound(string path, float[] notes, float spacing, float tail)
    {
        const int rate = 44100;
        int samples = Mathf.CeilToInt(((notes.Length - 1) * spacing + tail) * rate);
        int bytes = samples * 2;

        using (var writer = new BinaryWriter(File.Create(path)))
        {
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + bytes);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(rate);
            writer.Write(rate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(bytes);

            for (int i = 0; i < samples; i++)
            {
                float value = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float t = (float)i / rate - n * spacing;
                    if (t < 0f || t >= tail) continue;

                    float phase = 2f * Mathf.PI * notes[n] * t;
                    float envelope = Mathf.Min(1f, t / 0.006f)
                        * Mathf.Exp(-6f * t / tail)
                        * Mathf.Min(1f, (tail - t) / 0.015f);
                    value += envelope * (Mathf.Sin(phase) + 0.2f * Mathf.Sin(2.01f * phase));
                }
                writer.Write((short)(Mathf.Clamp(value * 0.32f, -1f, 1f) * 32767));
            }
        }
    }
}