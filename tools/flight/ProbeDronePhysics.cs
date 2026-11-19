using System;
using System.Collections.Generic;
using System.IO;
using AirBridge.Drone;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Deterministic local-physics probe; does not change the open scene or its physics.</summary>
public static class ProbeDronePhysics
{
    public static string Run()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode before this isolated probe.");
        const string outputDirectory="Artifacts/Diagnostics/flight-probe";Directory.CreateDirectory(outputDirectory);
        var scene = SceneManager.CreateScene("AirBridge isolated flight probe", new CreateSceneParameters(LocalPhysicsMode.Physics3D));
        var physics = scene.GetPhysicsScene();
        var samples = new List<string>();
        try
        {
            var ground = new GameObject("Probe ground"); SceneManager.MoveGameObjectToScene(ground,scene);
            ground.transform.position=Vector3.down*0.5f;
            ground.AddComponent<BoxCollider>().size=new Vector3(1000,1,1000);
            var aircraft = new GameObject("Probe aircraft"); SceneManager.MoveGameObjectToScene(aircraft,scene);
            aircraft.transform.position=new Vector3(0,0.25f,0);
            var box=aircraft.AddComponent<BoxCollider>();box.size=new Vector3(1.4f,0.4f,1.4f);
            var body=aircraft.AddComponent<Rigidbody>();body.mass=1;body.linearDamping=0.08f;body.angularDamping=0.12f;
            var controller=aircraft.AddComponent<QuadcopterPid>();controller.ResetController();
            void Step(float seconds,Vector3 command,float yaw=0)
            {
                controller.Command=command;controller.YawCommand=yaw;
                for(int n=0;n<Mathf.RoundToInt(seconds/0.02f);n++)
                {
                    controller.Step(0.02f);physics.Simulate(0.02f);
                    if(float.IsNaN(body.position.y) || body.position.magnitude>1000 || Vector3.Angle(aircraft.transform.up,Vector3.up)>70)
                        throw new InvalidOperationException("Unstable physics during "+command+": "+body.position);
                }
                samples.Add(JsonUtility.ToJson(new Sample { command=command, yaw=yaw, position=body.position, velocity=body.linearVelocity, rotation=body.rotation.eulerAngles }));
            }
            Step(1,Vector3.zero);
            float groundY=body.position.y;
            Step(4,Vector3.up);
            if(body.position.y<groundY+4)throw new InvalidOperationException("Takeoff failed.");
            Step(7,Vector3.zero);
            if(Mathf.Abs(body.linearVelocity.y)>0.5f)throw new InvalidOperationException("Hover did not settle.");
            Vector3 before=body.position;
            Step(4,Vector3.forward);
            if(body.position.z<before.z+4)throw new InvalidOperationException("Forward command did not move +Z.");
            Step(7,Vector3.zero);
            if(new Vector2(body.linearVelocity.x,body.linearVelocity.z).magnitude>1)throw new InvalidOperationException("Braking did not settle.");
            before=body.position; Step(3,Vector3.right);
            if(body.position.x<before.x+3)throw new InvalidOperationException("Strafe did not move +X.");
            Step(7,Vector3.zero);
            float heading=body.rotation.eulerAngles.y;Step(2,Vector3.zero,1);
            if(Mathf.DeltaAngle(heading,body.rotation.eulerAngles.y)<20)throw new InvalidOperationException("Yaw command failed.");
            Step(5,Vector3.zero);
            Step(15,Vector3.down);
            if(body.position.y>groundY+0.3f || Mathf.Abs(body.linearVelocity.y)>0.5f)throw new InvalidOperationException("Descent/ground contact failed.");
            body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;body.isKinematic=true;
            aircraft.transform.SetPositionAndRotation(new Vector3(0,0.25f,0),Quaternion.identity);
            body.position=aircraft.transform.position;body.rotation=aircraft.transform.rotation;Physics.SyncTransforms();
            body.isKinematic=false;controller.ResetController();
            Step(3,Vector3.up);
            if(body.position.y<3)throw new InvalidOperationException("Second takeoff after reset failed.");
            string output=outputDirectory+"/physics-probe.json";
            File.WriteAllText(output,"[\n"+string.Join(",\n",samples)+"\n]");
            return "PASS: takeoff, hover, +Z/+X translation, braking, yaw, descent/ground contact, second takeoff; "+samples.Count+" samples. "+output;
        }
        catch(Exception ex)
        {
            File.WriteAllText(outputDirectory+"/physics-probe-failed.json","{\"failure\":\""+ex.Message.Replace("\"","'")+"\",\"samples\":["+string.Join(",",samples)+"]}");
            throw;
        }
        finally { SceneManager.UnloadSceneAsync(scene); }
    }
    [Serializable] private sealed class Sample { public Vector3 command,position,velocity,rotation; public float yaw; }
}
