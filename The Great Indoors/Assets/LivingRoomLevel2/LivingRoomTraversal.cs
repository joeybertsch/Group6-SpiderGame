using UnityEngine;
using UnityEngine.SceneManagement;

// Level 2 only: simple camera-relative jumping. No additional gameplay packages.
public sealed class LivingRoomTraversal : MonoBehaviour {
    public CharacterController body;
    public Animator animator;
    public Camera view;
    public Transform[] checkpoints;
    public float footOffset;
    public float speed=20f, jumpHeight=13f, gravity=23f;
    public float initialYaw=0f;
    public bool useCheckpointHeading=true;
    public Vector3 HazardFeet { get { return Feet; } }
    float immuneUntil;
    string hazardMessage="";
    public void KillFromHazard(string reason){
        if(won || Time.time<immuneUntil)return;
        hazardMessage=reason+" - respawned";
        Respawn();
    }
    int progress;
    float vertical,yaw,pitch=20f,coyote;
    bool won;
    Vector3 Feet { get { return transform.position+Vector3.up*footOffset; } }
    void Start(){
        Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
        yaw=initialYaw;
        if(useCheckpointHeading&&checkpoints!=null&&checkpoints.Length>1){Vector3 d=checkpoints[1].position-checkpoints[0].position;yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;}
        Respawn();
    }
    void Respawn(){
        if(!body||checkpoints==null||checkpoints.Length==0)return;
        body.enabled=false;transform.position=checkpoints[progress].position-Vector3.up*footOffset+Vector3.up*.15f;body.enabled=true;vertical=0;coyote=0;immuneUntil=Time.time+.8f;
    }
    void Update(){
        float dt=Time.deltaTime;
        if(Input.GetKeyDown(KeyCode.Escape)){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
        if(Input.GetMouseButtonDown(1)&&!won){Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}
        if(Input.GetKeyDown(KeyCode.R)){SceneManager.LoadScene(SceneManager.GetActiveScene().name);return;}
        if(won||!body)return;
        if(Input.GetKeyDown(KeyCode.T)){Respawn();return;}
        if(Cursor.lockState==CursorLockMode.Locked){yaw+=Input.GetAxis("Mouse X")*3f;pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*2.5f,-10,65);}
        Vector3 f=Quaternion.Euler(0,yaw,0)*Vector3.forward;Vector3 right=Vector3.Cross(Vector3.up,f);
        Vector3 move=Vector3.ClampMagnitude(f*Input.GetAxisRaw("Vertical")+right*Input.GetAxisRaw("Horizontal"),1);
        if(animator){animator.SetFloat("Speed",move.magnitude);animator.SetBool("IsGrounded",body.isGrounded);}
        if(move.sqrMagnitude>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(move),720*dt);
        if(body.isGrounded){coyote=.14f;if(vertical<0)vertical=-2;}else coyote-=dt;
        if(Input.GetKeyDown(KeyCode.Space)&&coyote>0){vertical=Mathf.Sqrt(2*gravity*jumpHeight);coyote=0;if(animator)animator.SetTrigger("Jump");}
        vertical-=gravity*dt;CollisionFlags flags=body.Move((move*speed+Vector3.up*vertical)*dt);
        if((flags&CollisionFlags.Above)!=0&&vertical>0)vertical=0;
        if(checkpoints!=null&&body.isGrounded){for(int i=progress+1;i<checkpoints.Length;i++){
            Vector3 d=Feet-checkpoints[i].position;
            if(Mathf.Abs(d.y)<1.2f&&new Vector2(d.x,d.z).magnitude<4.5f){progress=i;if(progress==checkpoints.Length-1){won=true;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}break;}
        }}
        // The actual room floor is safe. Reset only if outside/below the geometry or manually requested.
        if(Feet.y< -8f)Respawn();
    }
    void LateUpdate(){
        if(!view)return;Vector3 focus=transform.position+Vector3.up*.9f;Quaternion rot=Quaternion.Euler(pitch,yaw,0);Vector3 direction=rot*Vector3.back;float dist=12f;
        RaycastHit hit;if(Physics.SphereCast(focus,.25f,direction,out hit,dist,~(1<<2),QueryTriggerInteraction.Ignore))dist=Mathf.Max(.65f,hit.distance-.3f);
        view.transform.position=focus+direction*dist;view.transform.rotation=rot;
    }
    void OnGUI(){
        GUI.Box(new Rect(12,12,380,92),"");
        string next=checkpoints!=null&&progress+1<checkpoints.Length?checkpoints[progress+1].name.Replace("Checkpoint - ",""):"Finish";
        GUI.Label(new Rect(24,20,350,22),won?"LEVEL 2 COMPLETE!":"Next: "+next);
        GUI.Label(new Rect(24,46,350,22),"WASD Move   Space Jump   T Retry   R Restart");
        if(Time.time<immuneUntil && hazardMessage.Length>0)GUI.Label(new Rect(24,67,350,22),hazardMessage);
    }
}
