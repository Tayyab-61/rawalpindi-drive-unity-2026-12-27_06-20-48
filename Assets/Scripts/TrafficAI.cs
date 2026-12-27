using System.Collections.Generic;
using UnityEngine;
// Traffic: cars + rickshaws road SEGMENTS par chalte hain (left lane), segment
// ke end par agla segment ya wapas mud jate hain. Pehle random waypoint ki
// taraf seedha chal kar buildings ke andar se guzarte thay.
public class TrafficAI : MonoBehaviour
{
    class Agent
    {
        public Rigidbody rb; public Vector3 a, b; public float t, speed; public int dir = 1;
    }
    List<Agent> agents = new List<Agent>(); CityGenerator city;
    System.Random rng = new System.Random(99);

    public void Init(CityGenerator c, int count = 14)
    {
        city = c;
        if (city == null || city.RoadSegments.Count == 0) return;
        for (int i = 0; i < count; i++)
        {
            bool rickshaw = i % 3 == 0;
            var seg = city.RoadSegments[rng.Next(city.RoadSegments.Count)];
            var go = new GameObject(rickshaw ? "Rickshaw" : "TrafficCar");
            var rb = go.AddComponent<Rigidbody>(); rb.mass = rickshaw ? 350 : 900;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var col = go.AddComponent<BoxCollider>();
            col.size = rickshaw ? new Vector3(1.3f,1.5f,2.6f) : new Vector3(1.7f,1.2f,4.2f);
            col.center = Vector3.up * 0.4f;
            if (rickshaw)
            {
                MatHelper.Box(go.transform, "Body", new Vector3(0,0.55f,-0.3f), new Vector3(1.3f,1.1f,1.7f), new Color(0.1f,0.55f,0.25f));
                MatHelper.Box(go.transform, "Front", new Vector3(0,0.45f,0.95f), new Vector3(0.9f,0.9f,0.8f), new Color(0.95f,0.8f,0.1f));
            }
            else
            {
                var cols = new[]{ Color.white, new Color(0.7f,0.7f,0.72f), new Color(0.2f,0.3f,0.6f), new Color(0.6f,0.15f,0.15f) };
                MatHelper.Box(go.transform, "Body", new Vector3(0,0.45f,0), new Vector3(1.7f,0.75f,4.2f), cols[i % cols.Length], 0.5f, 0.7f);
                MatHelper.Box(go.transform, "Cabin", new Vector3(0,1.0f,-0.2f), new Vector3(1.55f,0.6f,2.1f), new Color(0.1f,0.13f,0.18f), 0.8f, 0.9f);
            }
            foreach (var cc in go.GetComponentsInChildren<Collider>())
                if (cc.gameObject != go) Destroy(cc);
            var agent = new Agent { rb = rb, a = seg[0], b = seg[1],
                t = (float)rng.NextDouble(), speed = rickshaw ? 8f : 11f, dir = rng.Next(2) == 0 ? 1 : -1 };
            go.transform.position = LanePoint(agent) + Vector3.up * 0.6f;
            go.transform.rotation=Quaternion.LookRotation((agent.b-agent.a)*agent.dir);
            agents.Add(agent);
        }
    }
    Vector3 LanePoint(Agent ag)
    {
        Vector3 p = Vector3.Lerp(ag.a, ag.b, ag.t);
        Vector3 dirv = (ag.b - ag.a).normalized * ag.dir;
        Vector3 right = new Vector3(dirv.z, 0, -dirv.x);
        return p - right * 1.5f; // left lane (Pakistan left-hand traffic)
    }
    void FixedUpdate()
    {
        var player = GameManager.Instance ? GameManager.Instance.Player : null;
        foreach (var ag in agents)
        {
            float segLen = Vector3.Distance(ag.a, ag.b);
            if (segLen < 1f) continue;
            float sp = ag.speed;
            // Player saamne qareeb ho to slow (takkar se bachao)
            if (player)
            {
                Vector3 toPlayer = player.transform.position - ag.rb.position;
                if (toPlayer.magnitude < 11f && Vector3.Dot(ag.rb.transform.forward, toPlayer.normalized) > 0.6f) sp = 1.5f;
            }
            ag.t += ag.dir * sp * Time.fixedDeltaTime / segLen;
            if (ag.t > 1f || ag.t < 0f)
            {
                Vector3 junction=ag.dir>0?ag.b:ag.a;
                var choices=new List<(Vector3 a,Vector3 b,int dir)>();
                foreach(var seg in city.RoadSegments)
                {
                    if((seg[0]-junction).sqrMagnitude<.25f && (seg[1]-ag.a).sqrMagnitude>.25f && (seg[1]-ag.b).sqrMagnitude>.25f)
                        choices.Add((seg[0],seg[1],1));
                    else if((seg[1]-junction).sqrMagnitude<.25f && (seg[0]-ag.a).sqrMagnitude>.25f && (seg[0]-ag.b).sqrMagnitude>.25f)
                        choices.Add((seg[0],seg[1],-1));
                }
                if(choices.Count>0)
                {
                    var c=choices[rng.Next(choices.Count)];
                    ag.a=c.a; ag.b=c.b; ag.dir=c.dir; ag.t=c.dir>0?0:1;
                }
                else {ag.dir=-ag.dir;ag.t=Mathf.Clamp01(ag.t);}
            }
            Vector3 target = LanePoint(ag) + Vector3.up * 0.6f;
            Vector3 to = target - ag.rb.position; to.y = 0;
            if (to.sqrMagnitude > 0.01f)
            {
                Quaternion want = Quaternion.LookRotation(to.normalized);
                ag.rb.MoveRotation(Quaternion.Slerp(ag.rb.rotation, want, Time.fixedDeltaTime * 2.2f));
            }
            Vector3 vel = ag.rb.transform.forward * sp; vel.y = ag.rb.linearVelocity.y;
            ag.rb.linearVelocity = Vector3.Lerp(ag.rb.linearVelocity, vel, Time.fixedDeltaTime * 2.5f);
        }
    }
}

