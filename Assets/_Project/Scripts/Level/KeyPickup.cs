// ------------------------------------------------------------
// Fichier : KeyPickup.cs
// Autrice : SS — créé le 11/11/2026
// Rôle    : clé ramassée quand le joueur passe dessus.
// Modifs : 19/12/2026 SD — son par défaut si Pickup Sound est vide
// ------------------------------------------------------------
using ChaosTower.Player;
using UnityEngine;

namespace ChaosTower.Level
{
    public class KeyPickup : MonoBehaviour
    {
        public KeyColor color = KeyColor.Silver;
        public AudioClip pickupSound;

        private void OnTriggerEnter(Collider other)
        {
            var inventory = other.GetComponentInParent<PlayerInventory>();
            if (inventory == null) return;
            inventory.AddKey(color);
            AudioClip clip = pickupSound != null ? pickupSound : Audio.PickupSounds.ForKey(); // vide : son par défaut
            if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position);
            Destroy(gameObject);
        }
    }
}
