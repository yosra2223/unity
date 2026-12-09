using UnityEngine;
namespace FireReadyVR.Evacuation
{
    public class SmokeZone : MonoBehaviour
    {
        public float smokeHeight=1.25f;
        public BoxCollider volume;
        public ParticleSystem particles;
        bool inside;
        void Start()
        {
            // Le Particle System existait dans la scène, mais sa faible densité et
            // sa position sous le plafond le rendaient presque invisible en jeu.
            if (particles)
            {
                particles.transform.localPosition=new Vector3(0,1.65f,0);
                var main=particles.main;
                main.startLifetime=7f;
                main.startSpeed=.08f;
                main.startSize=2.2f;
                main.startColor=new Color(.48f,.52f,.56f,.58f);
                main.maxParticles=180;
                var emission=particles.emission;
                emission.rateOverTime=30f;
                var shape=particles.shape;
                shape.shapeType=ParticleSystemShapeType.Box;
                shape.scale=new Vector3(3.3f,.65f,2.7f);
                var renderer=particles.GetComponent<ParticleSystemRenderer>();
                if(renderer) { renderer.enabled=true; renderer.maxParticleSize=1f; }
                particles.Play(true);
            }

            // L'incendie reste dans la branche dangereuse, loin de l'itinéraire A.
            // Il est créé à l'exécution pour rendre le danger visible même dans
            // les scènes déjà enregistrées avant la mise à jour du constructeur.
            if (!GameObject.Find("Flamme rouge principale")) CreateFireVisual();
        }

        void CreateFireVisual()
        {
            Vector3 basePosition=new Vector3(7.2f,3.02f,11.2f);
            Material red=FireMaterial("Flamme rouge",new Color(1f,.12f,.025f));
            Material orange=FireMaterial("Flamme orange",new Color(1f,.34f,.035f));
            Material core=FireMaterial("Cœur lumineux du feu",new Color(1f,.72f,.12f));
            FireShape("Flamme rouge principale",basePosition+new Vector3(0,.65f,0),new Vector3(.62f,1.45f,.52f),red,-8f);
            FireShape("Flamme orange",basePosition+new Vector3(-.34f,.43f,.18f),new Vector3(.38f,1.02f,.38f),orange,13f);
            FireShape("Flamme orange secondaire",basePosition+new Vector3(.35f,.4f,-.12f),new Vector3(.36f,.92f,.34f),orange,-16f);
            FireShape("Cœur lumineux du feu",basePosition+new Vector3(0,.3f,-.22f),new Vector3(.22f,.62f,.22f),core,2f);
            var glow=new GameObject("Lueur du foyer");
            glow.transform.position=basePosition+new Vector3(0,.8f,0);
            glow.transform.SetParent(transform.root,true);
            var light=glow.AddComponent<Light>(); light.type=LightType.Point;
            light.color=new Color(1f,.22f,.045f); light.intensity=3f; light.range=7f;
        }

        static Material FireMaterial(string name,Color color)
        {
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(!shader) shader=Shader.Find("Standard");
            var material=new Material(shader){name=name,color=color};
            if(material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor",color*1.8f);
            }
            return material;
        }

        void FireShape(string name,Vector3 position,Vector3 scale,Material material,float tilt)
        {
            var flame=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flame.name=name; flame.transform.position=position; flame.transform.localScale=scale;
            flame.transform.rotation=Quaternion.Euler(0,0,tilt); flame.transform.SetParent(transform.root,true);
            flame.GetComponent<Renderer>().sharedMaterial=material;
            var collider=flame.GetComponent<Collider>(); if(collider) Destroy(collider);
        }

        void Update()
        {
            var g=GameManager.Instance;
            if(!g || !g.Active) return;
            bool now=volume.bounds.Contains(g.player.Head.position);
            if(now)
            {
                g.evacuation.passedSmoke=true;
                g.Objective="Restez sous la fumée, puis prenez l'escalier balisé.";
                bool high=g.player.Head.position.y-transform.position.y>smokeHeight;
                g.hud.SetSmoke(high);
                if(high) g.score.Error(name+":standing","smoke","Fumée : baissez la tête sous le seuil pédagogique de "+smokeHeight.ToString("0.00")+" m.");
                else g.score.Correct(name+":crouched");
            }
            else if(inside)
            {
                g.score.Correct("smoke:passed");
                g.hud.SetSmoke(false);
                g.Feedback("Zone de fumée franchie. Continuez vers les escaliers.");
            }
            inside=now;
        }
    }
}
