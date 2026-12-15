// Adapted from mihasm/unity-drone-control, see ThirdParty/UnityDroneControl/NOTICE.md.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AirBridge.Drone
{
[RequireComponent(typeof(Rigidbody))]
public sealed class QuadcopterPid : MonoBehaviour
{
    public Rigidbody rb;
    public Vector3 Command { get; set; }
    public float YawCommand { get; set; }
    public bool ActiveBrake { get; set; }

    // Horizontal velocity feedback in degrees per m/s. The attitude loop and rotor
    // limits still govern how quickly the aircraft actually tilts and decelerates.
    private const float BrakeSlope = 12f;
    private const float BrakeAttitudeGain = .19f;
    private float BrakeTilt => Mathf.Min(23f, maximumTilt);

    public bool Running { get; set; }
    public float horizontalSpeed = 8f;
    public float climbSpeed = 3f;
    public float yawSpeed = 45f;
    public float maximumTilt = 25f;
    public float maximumRotorForce = 12f;
    public float[] RotorForces { get; } = new float[4];
    private float payloadMass;
    internal float PayloadMass => payloadMass;
    private void Awake() { ResetController(); }
    private void FixedUpdate() { if (Running) Step(Time.fixedDeltaTime); }

    private Vector3 forward;
    private Vector3 forward_w;
    private Vector3 left;
    private Vector3 left_w;

    private Vector3 F1; // force vector
    private Vector3 F2;
    private Vector3 F3;
    private Vector3 F4;

    private Vector3 F_M_1; // torque vector
    private Vector3 F_M_2;
    private Vector3 F_M_3;
    private Vector3 F_M_4;

    private float F1m; // force magnitude for propellers
    private float F2m;
    private float F3m;
    private float F4m;

    private Vector3 h1;
    private Vector3 h2;
    private Vector3 h3;
    private Vector3 h4;

    private float r;

    private Vector3 pr1; // handles relative to object coordinate system
    private Vector3 pr2;
    private Vector3 pr3;
    private Vector3 pr4;

    private Vector3 pr1_w; // handles relative to world coordinate system
    private Vector3 pr2_w;
    private Vector3 pr3_w;
    private Vector3 pr4_w;

    private Vector3 v_map_x; // preslikava vektorja hitrosti
    private Vector3 v_map_z;

    private float v_scalar_x; // skalarna vrednost hitrosti
    private float v_scalar_z;

    private Vector3 v_r; // relative velocity
    private Vector3 omega_r; // relative angular velocity
    private Vector3 omega;
    private Vector3 height;
    private Vector3 phi; // lokalna rotacija
    private float phi_x; // lokalna rotacija
    private float phi_z; // lokalna rotacija
    private Vector3 x_parallel; // za dolocitev preslikave hitrosti
    private Vector3 z_parallel;

    public float velocity_control=1.0f;

    private Transform t;

	private float error_prior1; // PID
	private float integral_prior1;
	private float error1;
	private float desired_value1;
	private float actual_value1;
	private float integral1;
	private float derivative1;
	private float output1;
	private float bias1;

	private float error_prior2; // PID 
	private float integral_prior2;
	private float error2;
	private float desired_value2;
	private float actual_value2;
	private float integral2;
	private float derivative2;
	private float output2;
	private float bias2;

	private float error_prior3; // PID
	private float integral_prior3;
	private float error3;
	private float desired_value3;
	private float actual_value3;
	private float integral3;
	private float derivative3;
	private float output3;
	private float bias3;

	private float error_prior4; // PID 
	private float integral_prior4;
	private float error4;
	private float desired_value4;
	private float actual_value4;
	private float integral4;
	private float derivative4;
	private float output4;
	private float bias4;

	private float error_prior5; // PID 
	private float integral_prior5;
	private float error5;
	private float desired_value5;
	private float actual_value5;
	private float integral5;
	private float derivative5;
	private float output5;

	private float error_prior6; // PID 
	private float integral_prior6;
	private float error6;
	private float desired_value6;
	private float actual_value6;
	private float integral6;
	private float derivative6;
	private float output6;
	private float bias6;

	public float Kp=0.75f;
	public float Ki=0.3f;
	public float Kd=0f;

	public float Kp_r=0.06f;
	public float Ki_r=0.0f;
	public float Kd_r=0.025f;
	
	public float output_attenuation=1.0f;

	public float Kp5=0.65f;
	public float Ki5=0.2f;
	public float Kd5=0.0f;

	public float Kp6=0.02f;
	public float Ki6=0.004f;
	public float Kd6=0.0f;

	private double cur_time;
    private double last_time;
    private float dt;
    public float wind;

    private Vector3 wind_vec;
    private string s;

    public void ResetController()
    {
        rb = GetComponent<Rigidbody>();
        t = gameObject.transform;
        r=0.5f;
        forward=new Vector3(1.0f,0.0f,0.0f);
        left=new Vector3(0.0f,0.0f,1.0f);
		pr1=new Vector3(r,0.0f,r); // rocice propelerja
		pr2=new Vector3(r,0.0f,-r);
		pr3=new Vector3(-r,0.0f,r);
		pr4=new Vector3(-r,0.0f,-r);
		height=new Vector3(0.0f,0.2f,0.0f);
		wind_vec=new Vector3(1.0f,0.0f,0.0f);

		/*F1m=9.82f/4;
		F2m=9.82f/4;
		F3m=9.82f/4;
		F4m=9.82f/4;*/
		desired_value1=0;
		desired_value2=0;
		desired_value3=0;
		desired_value4=0;
		desired_value5=0;
		desired_value6=0;
		bias1=0;
		bias2=0;
		bias3=0;
		bias4=0;
		bias6=0;
		last_time=Time.fixedTime-0.02;
        error_prior1=error_prior2=error_prior3=error_prior4=error_prior5=error_prior6=0;
        integral_prior1=integral_prior2=integral_prior3=integral_prior4=integral_prior5=integral_prior6=0;
        Command=Vector3.zero; YawCommand=0; ActiveBrake=false;
        System.Array.Clear(RotorForces,0,4);
    }

    public void ClearClimbIntegral() => integral_prior5 = 0;

    public void SetPayloadMass(float dryMass, float cargoMass)
    {
        payloadMass = cargoMass;
        float mass = dryMass + cargoMass;
        if (Mathf.Approximately(rb.mass, mass)) return;
        rb.mass = mass;
        rb.ResetInertiaTensor();
    }

    public void Step(float deltaTime)
    {	
        desired_value1=-Command.z*horizontalSpeed*horizontalSpeed;
        desired_value2=-Command.x*horizontalSpeed*horizontalSpeed;
        float climbTarget=Command.y*climbSpeed;
        bool buildingClimb=payloadMass>0f && climbTarget>0f && climbTarget>desired_value5 && rb.linearVelocity.y>=0f;
        desired_value5=buildingClimb
            ? Mathf.Lerp(desired_value5,climbTarget,1f-Mathf.Exp(-deltaTime/(.45f*payloadMass)))
            : climbTarget;
        desired_value6=YawCommand*yawSpeed;

    	pr1_w=t.TransformDirection(pr1); // vektorji usmerjenosti osi
    	pr2_w=t.TransformDirection(pr2);
    	pr3_w=t.TransformDirection(pr3);
    	pr4_w=t.TransformDirection(pr4);

    	forward_w=t.TransformDirection(forward);
    	left_w=t.TransformDirection(left);

    	h1=t.position+t.TransformDirection(pr1+height); // rocice (oprijemalisca sile)
    	h2=t.position+t.TransformDirection(pr2+height);
    	h3=t.position+t.TransformDirection(pr3+height);
    	h4=t.position+t.TransformDirection(pr4+height);

		v_r = t.InverseTransformDirection(rb.linearVelocity);

		omega = transform.InverseTransformDirection(rb.angularVelocity);
		phi = t.rotation.eulerAngles;
		phi_x = phi.x;
		phi_z = -phi.z;
		if (phi_x > 180.0f) {
			phi_x -= 360.0f;
		}
		if (phi_x < -180.0f) {
			phi_x += 360.0f;
		}
		if (phi_z > 180.0f) {
			phi_z -= 360.0f;
		}
		if (phi_z < -180.0f) {
			phi_z += 360.0f;
		}
		x_parallel=Quaternion.AngleAxis(phi.y, Vector3.up)*forward;
		z_parallel=Quaternion.AngleAxis(phi.y, Vector3.up)*left;

		v_map_x = Vector3.Project(rb.linearVelocity,x_parallel);
		v_map_z = Vector3.Project(rb.linearVelocity,z_parallel);
		v_scalar_x = -Vector3.Dot(v_map_x,x_parallel)*v_map_x.magnitude;
		v_scalar_z = -Vector3.Dot(v_map_z,z_parallel)*v_map_z.magnitude;

        dt=Mathf.Max(deltaTime,0.0001f);

        // Speed feedback is signed speed squared. At a neutral stop, stored
        // braking error otherwise tilts the craft back through zero for seconds.
        // Release only that axis's integrator. Never write pose or velocity.
        const float stoppedSquared = .15f * .15f;
        if (Command.z == 0 && Mathf.Abs(v_scalar_z) < stoppedSquared) integral_prior1 = 0;
        if (Command.x == 0 && Mathf.Abs(v_scalar_x) < stoppedSquared) integral_prior2 = 0;

		actual_value1=v_scalar_z;
		error1=desired_value1-actual_value1;
		integral1=Mathf.Clamp(integral_prior1+error1*dt,-10f,10f);
		derivative1=(error1-error_prior1)/dt;
		output1=(Kp*error1+Ki*integral1+Kd*derivative1+bias1)*output_attenuation;
		error_prior1=error1;
		integral_prior1=integral1;

		actual_value2=v_scalar_x;
		error2=desired_value2-actual_value2;
		integral2=Mathf.Clamp(integral_prior2+error2*dt,-10f,10f);
		derivative2=(error2-error_prior2)/dt;
		output2=(Kp*error2+Ki*integral2+Kd*derivative2+bias2)*output_attenuation;
		error_prior2=error2;
		integral_prior2=integral2;

		float pitchTarget=Mathf.Clamp(-output1,-maximumTilt,maximumTilt);
		float rollTarget=Mathf.Clamp(-output2,-maximumTilt,maximumTilt);
        if (ActiveBrake)
        {
            // Remove the previous acceleration bias. A vector limit keeps the
            // stopping response consistent for diagonal and forward approaches.
            integral_prior1 = integral_prior2 = integral_prior5 = 0f;
            var velocity = new Vector2(Vector3.Dot(rb.linearVelocity,z_parallel),
                                      Vector3.Dot(rb.linearVelocity,x_parallel));
            var tilt = Vector2.ClampMagnitude(-velocity * BrakeSlope, BrakeTilt);
            pitchTarget = tilt.x;
            rollTarget = tilt.y;
        }
		// Model a heavier load taking longer to build accelerating tilt. Velocity correction
		// and braking keep the original response, as do the steady-state speed targets.
		bool accelerating = pitchTarget*Command.z + rollTarget*Command.x > 0f;
		float attitudeBlend = payloadMass > 0f && accelerating ? 1f-Mathf.Exp(-dt/(.8f*payloadMass)) : 1f;
		desired_value3=Mathf.Lerp(desired_value3,pitchTarget,attitudeBlend);
		desired_value4=Mathf.Lerp(desired_value4,rollTarget,attitudeBlend);

		actual_value3=phi_x;
		error3=desired_value3-actual_value3;
		integral3=Mathf.Clamp(integral_prior3+error3*dt,-10f,10f);
		derivative3=(error3-error_prior3)/dt;
		float attitudeGain = ActiveBrake ? BrakeAttitudeGain : Kp_r;
		output3=(attitudeGain*error3+Ki_r*integral3+Kd_r*derivative3+bias3);
		error_prior3=error3;
		integral_prior3=integral3;

		actual_value4=phi_z;
		error4=desired_value4-actual_value4;
		integral4=Mathf.Clamp(integral_prior4+error4*dt,-10f,10f);
		derivative4=(error4-error_prior4)/dt;
		output4=(attitudeGain*error4+Ki_r*integral4+Kd_r*derivative4+bias4);
		error_prior4=error4;
		integral_prior4=integral4;

		actual_value5=rb.linearVelocity.y;
		error5=desired_value5-actual_value5;
		integral5=Mathf.Clamp(integral_prior5+error5*dt,-10f,10f);
		derivative5=(error5-error_prior5)/dt;
		// A released kit changes mass without changing the pilot's speed target.
		float hoverForce=rb.mass*Physics.gravity.magnitude/4f;
        if (ActiveBrake)
        {
            // Hold vertical thrust while banking and bleed off climb/descent.
            hoverForce /= Mathf.Max(.8f, t.up.y);
            hoverForce -= rb.mass * actual_value5 * .45f;
        }
		output5=Kp5*error5+Ki5*integral5+Kd5*derivative5+hoverForce;
		error_prior5=error5;
		integral_prior5=integral5;

		actual_value6=Mathf.Rad2Deg*omega.y;
		error6=desired_value6-actual_value6;
		integral6=Mathf.Clamp(integral_prior6+error6*dt,-10f,10f);
		derivative6=(error6-error_prior6)/dt;
		output6=Kp6*error6+Ki6*integral6+Kd6*derivative6+bias6;
		error_prior6=error6;
		integral_prior6=integral6;

		F1m=Mathf.Clamp(-output3-output4+output5-output6,0f,maximumRotorForce); // Force magnitude
		F2m=Mathf.Clamp(+output3-output4+output5+output6,0f,maximumRotorForce);
		F3m=Mathf.Clamp(-output3+output4+output5+output6,0f,maximumRotorForce);
		F4m=Mathf.Clamp(+output3+output4+output5-output6,0f,maximumRotorForce);

		RotorForces[0]=F1m; RotorForces[1]=F2m; RotorForces[2]=F3m; RotorForces[3]=F4m;
        F1=t.up.normalized*F1m; // vektorji sile
    	F2=t.up.normalized*F2m;
    	F3=t.up.normalized*F3m;
    	F4=t.up.normalized*F4m;

    	F_M_1=left_w.normalized*F1m*0.1f; // vektorji momenta
    	F_M_2=-left_w.normalized*F2m*0.1f;
    	F_M_3=left_w.normalized*F3m*0.1f;
    	F_M_4=-left_w.normalized*F4m*0.1f;

		rb.AddForceAtPosition(F1, h1);
		rb.AddForceAtPosition(F2, h2);
		rb.AddForceAtPosition(F3, h3);
		rb.AddForceAtPosition(F4, h4);

		rb.AddForceAtPosition(F_M_1, h1);
		rb.AddForceAtPosition(F_M_2, h2);
		rb.AddForceAtPosition(F_M_3, h3);
		rb.AddForceAtPosition(F_M_4, h4);

		rb.AddForceAtPosition(wind_vec*wind, transform.position);
    }

}
}
