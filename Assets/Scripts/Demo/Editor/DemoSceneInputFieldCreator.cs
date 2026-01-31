using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Reflection;


namespace PFC.Demo.Editor
{
    /// <summary>
    /// Editor script to create missing InputField GameObjects in the DemoScene.
    /// Run via menu: PFC > Create Missing Demo InputFields
    /// </summary>
    public static class DemoSceneInputFieldCreator
    {
        private static readonly (string sectionName, string inputFieldName, string placeholder, string fieldName)[] MissingInputFields = new[]
        {
            ("Cloud SaveSection", "CloudSaveKeyInput", "Enter key...", "_cloudSaveKeyInput"),
            ("Cloud SaveSection", "CloudSaveValueInput", "Enter value...", "_cloudSaveValueInput"),
            ("LeaderboardsSection", "LeaderboardIdInput", "Leaderboard ID...", "_leaderboardIdInput"),
            ("LeaderboardsSection", "ScoreInput", "Score...", "_scoreInput"),
            ("Remote ConfigSection", "ConfigKeyInput", "Config key...", "_configKeyInput"),
            ("Rate LimitSection", "RateLimitKeyInput", "Rate limit key...", "_rateLimitKeyInput"),
            ("Rate LimitSection", "CooldownSecondsInput", "Seconds...", "_cooldownSecondsInput"),
        };

        [MenuItem("PFC/Create Missing Demo InputFields")]
        public static void CreateMissingInputFields()
        {
            // Find an existing InputField to use as template
            var existingInputField = Object.FindFirstObjectByType<InputField>();
            if (existingInputField == null)
            {
                UnityEngine.Debug.LogError("[DemoSceneInputFieldCreator] No existing InputField found in scene to use as template!");
                return;
            }

            UnityEngine.Debug.Log($"[DemoSceneInputFieldCreator] Using {existingInputField.gameObject.name} as template");

            int createdCount = 0;
            int skippedCount = 0;

            foreach (var (sectionName, inputFieldName, placeholder, fieldName) in MissingInputFields)
            {
                // Check if this InputField already exists
                var existing = FindInputFieldByName(inputFieldName);
                if (existing != null)
                {
                    UnityEngine.Debug.Log($"[DemoSceneInputFieldCreator] InputField already exists: {inputFieldName}");
                    skippedCount++;
                    continue;
                }

                // Find the parent section
                var section = FindSectionByName(sectionName);
                if (section == null)
                {
                    UnityEngine.Debug.LogWarning($"[DemoSceneInputFieldCreator] Section not found: {sectionName}");

                    // Try alternate names
                    section = FindSectionByName(sectionName.Replace(" ", ""));
                    if (section == null)
                    {
                        UnityEngine.Debug.LogWarning($"[DemoSceneInputFieldCreator] Could not find section for: {inputFieldName}");
                        continue;
                    }
                }

                // Create the InputField
                var newInputField = CreateInputField(inputFieldName, section, placeholder, existingInputField);
                if (newInputField != null)
                {
                    UnityEngine.Debug.Log($"[DemoSceneInputFieldCreator] Created: {inputFieldName} in {section.name}");
                    createdCount++;
                }
            }

            // Mark scene as dirty
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            UnityEngine.Debug.Log($"[DemoSceneInputFieldCreator] ========== SUMMARY ==========");
            UnityEngine.Debug.Log($"[DemoSceneInputFieldCreator] Created: {createdCount} InputFields");
            UnityEngine.Debug.Log($"[DemoSceneInputFieldCreator] Skipped (already exist): {skippedCount}");
            UnityEngine.Debug.Log($"[DemoSceneInputFieldCreator] Remember to SAVE THE SCENE (Ctrl+S)!");
            UnityEngine.Debug.Log($"[DemoSceneInputFieldCreator] Then run: PFC > Wire Up Demo Scene Buttons");
        }

        private static InputField FindInputFieldByName(string name)
        {
            var inputFields = Object.FindObjectsByType<InputField>(FindObjectsSortMode.None);
            foreach (var inputField in inputFields)
            {
                if (inputField.gameObject.name == name ||
                    inputField.gameObject.name.Replace(" ", "") == name)
                {
                    return inputField;
                }
            }
            return null;
        }

        private static Transform FindSectionByName(string sectionName)
        {
            // Find all GameObjects and look for the section
            var allObjects = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);

            foreach (var obj in allObjects)
            {
                string normalizedObjName = obj.name.Replace(" ", "").ToLower();
                string normalizedSectionName = sectionName.Replace(" ", "").ToLower();

                if (normalizedObjName == normalizedSectionName ||
                    normalizedObjName.Contains(normalizedSectionName) ||
                    obj.name == sectionName)
                {
                    return obj.transform;
                }
            }
            return null;
        }

        private static InputField CreateInputField(string name, Transform parent, string placeholder, InputField template)
        {
            // Duplicate the template
            var newObj = Object.Instantiate(template.gameObject, parent);
            newObj.name = name;

            // Get the InputField component
            var inputField = newObj.GetComponent<InputField>();
            if (inputField == null)
            {
                Object.DestroyImmediate(newObj);
                return null;
            }

            // Clear any existing text
            inputField.text = "";

            // Set placeholder text
            if (inputField.placeholder != null)
            {
                var placeholderText = inputField.placeholder as Text;
                if (placeholderText != null)
                {
                    placeholderText.text = placeholder;
                }
            }

            // Position the InputField at the top of the section's children
            // (after the header but before buttons)
            newObj.transform.SetSiblingIndex(1);

            // Register undo
            Undo.RegisterCreatedObjectUndo(newObj, $"Create {name}");

            return inputField;
        }

        [MenuItem("PFC/List Scene Sections (Debug)")]
        public static void ListSceneSections()
        {
            UnityEngine.Debug.Log("[DemoSceneInputFieldCreator] Listing all potential section GameObjects:");

            var allObjects = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            foreach (var obj in allObjects)
            {
                if (obj.name.ToLower().Contains("section"))
                {
                    UnityEngine.Debug.Log($"  - {obj.name} (parent: {(obj.transform.parent != null ? obj.transform.parent.name : "none")})");
                }
            }

            UnityEngine.Debug.Log("[DemoSceneInputFieldCreator] Listing all InputFields:");
            var inputFields = Object.FindObjectsByType<InputField>(FindObjectsSortMode.None);
            foreach (var inputField in inputFields)
            {
                UnityEngine.Debug.Log($"  - {inputField.gameObject.name}");
            }
        }
    }
}
