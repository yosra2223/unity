using UnityEngine;

namespace FireReadyVR.Evacuation
{
    /// <summary>Rotates small, safe-to-bypass incident layouts between mission launches.</summary>
    public class ScenarioVariation : MonoBehaviour
    {
        static int lastLayout = -1;
        static readonly string[] Briefings =
        {
            "Variante : des débris bloquent la gauche, passez à droite.",
            "Variante : des débris bloquent la droite, passez à gauche.",
            "Variante : deux groupes de débris sont dans le couloir."
        };

        public GameObject[] layouts;
        public ParticleSystem smoke;
        public string IncidentBriefing { get; private set; }

        public void ApplyNext()
        {
            int count = layouts != null && layouts.Length > 0 ? layouts.Length : Briefings.Length;
            lastLayout = (lastLayout + 1) % count;
            if (layouts != null && layouts.Length > 0)
            {
                for (int i = 0; i < layouts.Length; i++)
                    if (layouts[i]) layouts[i].SetActive(i == lastLayout);
            }
            else CreateRuntimeLayout(lastLayout);

            IncidentBriefing = Briefings[lastLayout % Briefings.Length];
            if (!smoke)
            {
                var smokeZone = FindAnyObjectByType<SmokeZone>();
                if (smokeZone) smoke = smokeZone.particles;
            }
            if (!smoke) return;

            var emission = smoke.emission;
            emission.rateOverTime = lastLayout == 0 ? 10f : lastLayout == 1 ? 17f : 24f;
        }

        void CreateRuntimeLayout(int layoutIndex)
        {
            var oldLayout = transform.Find("Obstacles de la variante");
            if (oldLayout) Destroy(oldLayout.gameObject);
            var environment = GameObject.Find("Environment");
            var parent = environment ? environment.transform : transform;
            var group = new GameObject("Obstacles de la variante");
            group.transform.SetParent(parent, false);
            if (layoutIndex == 0) AddDebris(group.transform, new Vector3(-.9f, 3.34f, 9.2f));
            else if (layoutIndex == 1) AddDebris(group.transform, new Vector3(.9f, 3.34f, 11.4f));
            else
            {
                AddDebris(group.transform, new Vector3(-.9f, 3.34f, 8.8f));
                AddDebris(group.transform, new Vector3(.9f, 3.34f, 12.4f));
            }
        }

        static void AddDebris(Transform parent, Vector3 position)
        {
            var debris = GameObject.CreatePrimitive(PrimitiveType.Cube);
            debris.name = "Débris de bureau";
            debris.transform.SetParent(parent, true);
            debris.transform.position = position;
            debris.transform.localScale = new Vector3(.8f, .68f, .85f);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            debris.GetComponent<Renderer>().sharedMaterial = new Material(shader)
            {
                name = "Débris bois",
                color = new Color(.56f, .36f, .22f)
            };
        }
    }
}
