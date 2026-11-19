using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using AirBridge.Mission;
using AirBridge.VR;
using UnityEngine;

/// <summary>Test-only external pilot, not an in-game autopilot. Never persists commands/settings.</summary>
public static class VerifyPart2Route
{
    public static async Task<string> Run()
    {
        const string outputDirectory="Artifacts/Diagnostics/flight-route";Directory.CreateDirectory(outputDirectory);
        var mission=UnityEngine.Object.FindFirstObjectByType<FlightMission>();
        if(mission==null || !Application.isPlaying)throw new InvalidOperationException("Open Part2Flight in Play mode.");
        var input=mission.GetComponent<FlightInput>();bool enabled=input.enabled;float scale=Time.timeScale;
        var samples=new List<string>();bool passed=false;float wall=Time.realtimeSinceStartup;
        int instance=mission.GetInstanceID();
        try
        {
            input.enabled=false;Time.timeScale=3;
            mission.ResetFlight();mission.BeginFlight();
            var from=mission.launch.position;var to=mission.destination.position;
            float cruise=Mathf.Max(from.y,to.y)+15;
            for(int i=0;i<=20;i++){Vector3 p=Vector3.Lerp(from,to,i/20f);cruise=Mathf.Max(cruise,mission.heightfield.Sample(p.x,p.z)+12);}
            int phase=0;
            float Axis(float v,float max) => Mathf.Sign(v)*Mathf.Pow(Mathf.Clamp01(Mathf.Abs(v)/max),2);
            void Sample(string label) {samples.Add(JsonUtility.ToJson(new SampleData {label=label,instance=instance,frame=Time.frameCount,elapsed=mission.Elapsed,distance=mission.Distance,position=mission.Body.position,velocity=mission.Body.linearVelocity,state=mission.State.ToString()}));}
            Sample("launch");
            while(Time.realtimeSinceStartup-wall<65 && mission.State==FlightState.Flying)
            {
                var body=mission.Body;
                Vector3 target=phase==0?new Vector3(from.x,cruise,from.z):new Vector3(to.x,phase==1?cruise:to.y+.12f,to.z);
                Vector3 delta=target-body.position;
                Vector3 velocity=new Vector3(delta.x*.6f-body.linearVelocity.x*.8f,0,delta.z*.6f-body.linearVelocity.z*.8f);
                velocity=Vector3.ClampMagnitude(velocity,6);
                Quaternion heading=Quaternion.Euler(0,mission.transform.eulerAngles.y,0);
                Vector3 local=Quaternion.Inverse(heading)*velocity;
                float climb=Mathf.Clamp(delta.y*1.2f,-.6f,2.5f);
                mission.controller.Command=new Vector3(Axis(local.x,mission.controller.horizontalSpeed),climb/mission.controller.climbSpeed,Axis(local.z,mission.controller.horizontalSpeed));
                mission.controller.YawCommand=0;
                if(phase==0 && Mathf.Abs(delta.y)<.7f){phase=1;Sample("cruise-height");}
                else if(phase==1 && mission.Distance<1 && new Vector2(body.linearVelocity.x,body.linearVelocity.z).magnitude<.6f){phase=2;Sample("above-arrival-pad");}
                await Task.Delay(50);
            }
            Sample("result");
            string report=outputDirectory+"/full-route.json";
            File.WriteAllText(report,"[\n"+string.Join(",\n",samples)+"\n]");
            if(mission.State!=FlightState.Succeeded)throw new InvalidOperationException("Route did not complete: "+mission.State+" / "+mission.Outcome+" / distance "+mission.Distance+" / "+mission.Body.position+" / "+mission.Body.linearVelocity);
            passed=true;
            return "PASS: actual hospital takeoff -> cruise -> patient pad touchdown -> success; "+mission.Elapsed.ToString("0.0")+" simulated seconds, "+(Time.realtimeSinceStartup-wall).ToString("0.0")+" wall seconds. "+report;
        }
        finally
        {
            Time.timeScale=scale;input.enabled=enabled;
            if(passed)mission.ResetFlight();
        }
    }
    [Serializable] private sealed class SampleData {public string label,state;public int instance,frame;public float elapsed,distance;public Vector3 position,velocity;}
}
