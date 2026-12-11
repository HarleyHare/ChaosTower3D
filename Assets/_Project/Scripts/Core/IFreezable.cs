// ------------------------------------------------------------
// Fichier : IFreezable.cs
// Autrice : SD — créé le 11/12/2026
// Rôle : contrat de ce qui peut être figé par le pouvoir de
//        l'étage 3 (FreezePower). À implémenter par l'IA des
//        ennemis : pendant le gel, l'ennemi ne bouge plus
//        (NavMeshAgent arrêté), n'attaque plus, mais peut
//        toujours recevoir des dégâts.
// Modifs :
// ------------------------------------------------------------
namespace ChaosTower
{
    public interface IFreezable
    {
        /// <summary>Fige l'objet pendant duration secondes (un nouveau gel prolonge le gel en cours).</summary>
        void Freeze(float duration);

        /// <summary>Vrai tant que l'objet est figé.</summary>
        bool IsFrozen { get; }
    }
}
