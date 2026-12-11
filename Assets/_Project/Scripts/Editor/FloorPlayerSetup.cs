// ------------------------------------------------------------
// Fichier : FloorPlayerSetup.cs
// Autrice : SD — créé le 07/12/2026
// Rôle : outil d'éditeur. Menu ChaosTower > Équiper le joueur > Étage 1/2/3 :
//        pose sur le joueur de la scène ouverte tout ce qu'il faut pour
//        jouer l'étage (armes de l'univers, inventaire, score, santé,
//        pouvoir de l'étage, son de blessure). Annulable avec Ctrl + Z.
//        Le HUD (Canvas) reste à placer par la propriétaire de la scène.
// Modifs : 11/12/2026 SD — étage 3 : gel (FreezePower) au lieu de la téléportation
// ------------------------------------------------------------
using ChaosTower.Player;
using ChaosTower.Powers;
using ChaosTower.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ChaosTower.EditorTools
{
    public static class FloorPlayerSetup
    {
        private const string WeaponFolder = "Assets/_Project/Data/Weapons";
        private const string PowerFolder = "Assets/_Project/Data/Powers";
        private const string ControlsPath = "Assets/_Project/Data/Resources/ChaosTowerControls.inputactions";
        private const string PlayerHurtSound = "Assets/_Project/Audio/SFX/SFX_Player_Hurt.wav";

        // Noms affichés des armes (en anglais, comme le HUD) : corps à corps, arme de poing, arme rafale
        private static readonly string[][] WeaponNames =
        {
            new[] { "Knife", "Gun", "SMG" },                                       // étage 1 : noms déjà en place
            new[] { "Dagger", "Wand", "SMG" },                                      // étage 2 : noms choisis par l'équipe
            new[] { "Lightsaber", "Blaster", "Blaster Rifle" }                     // étage 3
        };
        private static readonly string[] SlotFiles = { "Knife", "Pistol", "MachineGun" };

        [MenuItem("ChaosTower/Équiper le joueur/Étage 1 (Wolfenstein)")]
        private static void Floor1() => Equip(1);

        [MenuItem("ChaosTower/Équiper le joueur/Étage 2 (Harry Potter)")]
        private static void Floor2() => Equip(2);

        [MenuItem("ChaosTower/Équiper le joueur/Étage 3 (Star Wars)")]
        private static void Floor3() => Equip(3);

        private static void Equip(int floor)
        {
            var controller = Object.FindAnyObjectByType<PlayerController>();
            if (controller == null)
            {
                EditorUtility.DisplayDialog("Joueur introuvable", "Aucun objet avec un PlayerController dans la scène ouverte.", "OK");
                return;
            }

            GameObject player = controller.gameObject;
            Transform cam = GetCamera(controller);
            if (cam == null)
            {
                EditorUtility.DisplayDialog("Caméra introuvable", "Le joueur n'a pas de caméra (champ Player Camera ou enfant).", "OK");
                return;
            }

            Undo.SetCurrentGroupName($"Équiper le joueur (étage {floor})");
            int undoGroup = Undo.GetCurrentGroup();
            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);

            AudioSource audio = GetOrAdd<AudioSource>(player, out bool newAudio);
            if (newAudio)
            {
                audio.playOnAwake = false;
                audio.spatialBlend = 0f; // sons du joueur en 2D (TDD)
            }

            GetOrAdd<PlayerInventory>(player, out _);
            GetOrAdd<PlayerScore>(player, out _);

            PlayerHealth health = GetOrAdd<PlayerHealth>(player, out _);
            SetRef(health, "hurtSound", AssetDatabase.LoadAssetAtPath<AudioClip>(PlayerHurtSound));

            SetupWeapons(player, cam, audio, controls, floor);
            SetupPower(player, cam, audio, controls, floor);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(player.scene);
            Debug.Log($"[Étage {floor}] {player.name} équipé : {string.Join(", ", WeaponNames[floor - 1])}, " +
                      $"pouvoir : {(floor == 1 ? "aucun" : floor == 2 ? "potion" : "gel")}. Enregistre la scène (Ctrl + S).", player);
        }

        // ------------------------------------------------------------------ Armes

        private static void SetupWeapons(GameObject player, Transform cam, AudioSource audio, InputActionAsset controls, int floor)
        {
            var data = new WeaponData[3];
            for (int i = 0; i < 3; i++) data[i] = GetOrCreateWeaponData(floor, i);

            var manager = player.GetComponent<WeaponManager>();
            if (manager != null)
            {
                // Le joueur a déjà ses armes : on change seulement leurs réglages pour ceux de l'étage
                var slots = new SerializedObject(manager).FindProperty("slots");
                for (int i = 0; i < slots.arraySize && i < 3; i++)
                    if (slots.GetArrayElementAtIndex(i).objectReferenceValue is Weapon weapon)
                        SetRef(weapon, "data", data[i]);
                return;
            }

            var flashGo = new GameObject("MuzzleFlash");
            Undo.RegisterCreatedObjectUndo(flashGo, "MuzzleFlash");
            flashGo.transform.SetParent(cam, false);
            flashGo.transform.localPosition = new Vector3(0f, -0.2f, 0.6f);
            var flash = flashGo.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.color = new Color(1f, 0.85f, 0.5f);
            flash.range = 8f;
            flash.intensity = 3f;
            flash.enabled = false;

            var holder = new GameObject("Weapons");
            Undo.RegisterCreatedObjectUndo(holder, "Weapons");
            holder.transform.SetParent(cam, false);

            Weapon[] weapons =
            {
                CreateWeapon<MeleeWeapon>(holder, "Melee", data[0], cam, audio, null),
                CreateWeapon<HitscanWeapon>(holder, "Handgun", data[1], cam, audio, flash),
                CreateWeapon<HitscanWeapon>(holder, "Automatic", data[2], cam, audio, flash)
            };

            manager = Undo.AddComponent<WeaponManager>(player);
            var so = new SerializedObject(manager);
            so.FindProperty("controls").objectReferenceValue = controls;
            var slotsProp = so.FindProperty("slots");
            slotsProp.arraySize = 3;
            for (int i = 0; i < 3; i++) slotsProp.GetArrayElementAtIndex(i).objectReferenceValue = weapons[i];
            // Règle du MGDD : corps à corps et arme de poing au départ, l'arme rafale se ramasse
            var unlocked = so.FindProperty("startUnlocked");
            unlocked.arraySize = 3;
            unlocked.GetArrayElementAtIndex(0).boolValue = true;
            unlocked.GetArrayElementAtIndex(1).boolValue = true;
            unlocked.GetArrayElementAtIndex(2).boolValue = false;
            so.FindProperty("startSlot").intValue = WeaponManager.HandgunSlot;
            so.ApplyModifiedProperties();
        }

        private static Weapon CreateWeapon<T>(GameObject holder, string name, WeaponData data,
            Transform aim, AudioSource audio, Light flash) where T : Weapon
        {
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, name);
            go.transform.SetParent(holder.transform, false);
            var weapon = go.AddComponent<T>();
            var so = new SerializedObject(weapon);
            so.FindProperty("data").objectReferenceValue = data;
            so.FindProperty("aimOrigin").objectReferenceValue = aim;
            so.FindProperty("audioSource").objectReferenceValue = audio;
            so.FindProperty("muzzleFlash").objectReferenceValue = flash;
            so.FindProperty("hitMask").intValue = ~(1 << 2); // tout sauf « Ignore Raycast »
            so.ApplyModifiedProperties();
            return weapon;
        }

        /// <summary>
        /// Réglages d'une arme de l'étage. S'ils n'existent pas (étage 3), ils sont copiés depuis l'étage 1
        /// avec le bon nom : mêmes valeurs (MGDD), sprites et sons à remplacer par ceux de l'univers.
        /// </summary>
        private static WeaponData GetOrCreateWeaponData(int floor, int slot)
        {
            string path = $"{WeaponFolder}/WD_EP{floor}_{SlotFiles[slot]}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
            if (existing != null) return existing;

            string source = $"{WeaponFolder}/WD_EP1_{SlotFiles[slot]}.asset";
            if (!AssetDatabase.CopyAsset(source, path))
            {
                Debug.LogError($"Impossible de créer {path} depuis {source}.");
                return AssetDatabase.LoadAssetAtPath<WeaponData>(source);
            }

            var created = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
            var so = new SerializedObject(created);
            so.FindProperty("displayName").stringValue = WeaponNames[floor - 1][slot];
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log($"Créé {path} (copie de l'étage 1) : sprites et sons provisoires.", created);
            return created;
        }

        // ------------------------------------------------------------------ Pouvoir

        private static void SetupPower(GameObject player, Transform cam, AudioSource audio, InputActionAsset controls, int floor)
        {
            var manager = player.GetComponent<PowerManager>();

            // Étage 1 : pas de pouvoir
            if (floor == 1)
            {
                if (manager != null) SetRef(manager, "activePower", null);
                return;
            }

            Power power = floor == 2
                ? GetOrAdd<PotionPower>(player, out _)
                : (Power)GetOrAdd<FreezePower>(player, out _);

            string dataPath = floor == 2 ? $"{PowerFolder}/PD_EP2_Potion.asset" : $"{PowerFolder}/PD_EP3_Freeze.asset";
            var so = new SerializedObject(power);
            so.FindProperty("data").objectReferenceValue = AssetDatabase.LoadAssetAtPath<PowerData>(dataPath);
            so.FindProperty("aimOrigin").objectReferenceValue = cam;
            so.FindProperty("audioSource").objectReferenceValue = audio;
            so.ApplyModifiedProperties();

            if (manager == null) manager = Undo.AddComponent<PowerManager>(player);
            SetRef(manager, "controls", controls);
            SetRef(manager, "activePower", power);

            // Étage 2 : aperçu de chute de la potion (script de Serena)
            if (floor == 2) GetOrAdd<PotionAimPreview>(player, out _);
        }

        // ------------------------------------------------------------------ Outils

        private static Transform GetCamera(PlayerController controller)
        {
            var field = new SerializedObject(controller).FindProperty("playerCamera");
            if (field != null && field.objectReferenceValue is Camera assigned) return assigned.transform;
            Camera child = controller.GetComponentInChildren<Camera>();
            return child != null ? child.transform : null;
        }

        private static T GetOrAdd<T>(GameObject go, out bool added) where T : Component
        {
            T existing = go.GetComponent<T>();
            added = existing == null;
            return existing != null ? existing : Undo.AddComponent<T>(go);
        }

        private static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(field);
            if (prop == null) return;
            prop.objectReferenceValue = value;
            so.ApplyModifiedProperties();
        }
    }
}
