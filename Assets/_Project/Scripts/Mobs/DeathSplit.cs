using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Splitting mob: on death it breaks into several smaller mobs (MobData.split). The pieces keep the parent's
    /// strength and do not count toward the wave. Pieces can split further if their own MobData says so.
    /// </summary>
    [RequireComponent(typeof(Mob))]
    public class DeathSplit : MonoBehaviour
    {
        private Transform target;
        private SplitSettings settings;

        public void Configure(Transform target, SplitSettings settings)
        {
            this.target = target;
            this.settings = settings;
            GetComponent<Health>().Died += Split;
        }

        private void Split()
        {
            if (settings == null || settings.piece == null || settings.piece.prefab == null) return;

            Mob parent = GetComponent<Mob>();
            float healthFactor = parent.Health.Max / parent.Data.maxHealth;
            float startAngle = Random.Range(0f, 360f);

            for (int i = 0; i < settings.count; i++)
            {
                Vector3 offset = Quaternion.Euler(0f, 0f, startAngle + 360f * i / settings.count) * Vector3.right * settings.scatter;
                // Pieces belong to the parent's floor, so they freeze together with it
                Mob piece = Instantiate(settings.piece.prefab, transform.position + offset, Quaternion.identity, transform.parent);
                piece.Init(settings.piece, target, parent.Strength, null, healthFactor, parent.DamageFactor, parent.Teamwork);
            }
        }
    }
}
