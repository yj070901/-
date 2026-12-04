using UnityEngine;
using UnityEngine.InputSystem;

public class OnlyJumpSkater : MonoBehaviour
{
    public OnlyJumpGame game;
    public float moveSpeed = 8.2f, jumpPower = 10.6f;
    bool grounded, jumpQueued;
    float coyote;
    public Vector3 MoveDirection { get; private set; }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.escapeKey.wasPressedThisFrame && game.started) game.ToggleMenu();
            if (kb.rKey.wasPressedThisFrame && (game.gameOver || game.won || game.started)) { game.ResetRun(); return; }
            if (kb.spaceKey.wasPressedThisFrame && game.started && !game.menuOpen) jumpQueued = true;
            if ((game.gameOver || game.won) && kb.spaceKey.wasPressedThisFrame) { game.ResetRun(); jumpQueued = false; }
        }
        if ((game.gameOver || game.won) && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        { game.ResetRun(); jumpQueued = false; }
    }

    void FixedUpdate()
    {
        if (game == null || game.gameOver || game.won || !game.started || game.menuOpen) return;
        var kb = Keyboard.current;
        Vector2 input = Vector2.zero;
        if (kb != null)
        {
            if (kb.aKey.isPressed) input.x -= 1;
            if (kb.dKey.isPressed) input.x += 1;
            if (kb.sKey.isPressed) input.y -= 1;
            if (kb.wKey.isPressed) input.y += 1;
        }
        if(input.sqrMagnitude>1)input.Normalize();
        Vector3 cameraRelative=new Vector3(input.x,0,input.y);
        MoveDirection=Quaternion.Euler(0,game.CameraYaw,0)*cameraRelative;
        grounded = Physics.SphereCast(transform.position + Vector3.up * .38f, .22f, Vector3.down, out _, .22f, ~0, QueryTriggerInteraction.Ignore);
        var v = game.body.linearVelocity;
        bool braking = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
        if (braking)
        {
            v.x = Mathf.MoveTowards(v.x, 0, Time.fixedDeltaTime * 8f);
            v.z = Mathf.MoveTowards(v.z, 0, Time.fixedDeltaTime * 8f);
        }
        else if (input.sqrMagnitude > 0)
        {
            float acceleration = grounded ? game.steeringAcceleration : game.steeringAcceleration * .4f;
            Vector3 horizontal=new Vector3(v.x,0,v.z);
            horizontal=Vector3.MoveTowards(horizontal,MoveDirection*moveSpeed,Time.fixedDeltaTime*acceleration);
            v.x=horizontal.x;v.z=horizontal.z;
        }
        else
        {
            float friction = grounded ? 2.2f : .25f;
            v.x = Mathf.MoveTowards(v.x, 0, Time.fixedDeltaTime * friction);
            v.z = Mathf.MoveTowards(v.z, 0, Time.fixedDeltaTime * friction);
        }
        Vector3 horizontalSpeed=new Vector3(v.x,0,v.z);
        if(horizontalSpeed.magnitude>moveSpeed){horizontalSpeed=horizontalSpeed.normalized*moveSpeed;v.x=horizontalSpeed.x;v.z=horizontalSpeed.z;}
        game.body.linearVelocity = v;
        coyote = grounded ? .12f : Mathf.Max(0, coyote - Time.fixedDeltaTime);
        if (jumpQueued && coyote > 0)
        {
            v = game.body.linearVelocity; v.y = jumpPower; game.body.linearVelocity = v;
            grounded = false; coyote = 0;
        }
        jumpQueued = false;
    }

    void OnCollisionEnter(Collision c)
    {
        foreach (var contact in c.contacts)
        {
            if (contact.normal.y < .55f) continue;
            if (c.gameObject.name == "CHECKPOINT") game.ReachCheckpoint(transform.position);
            if (c.gameObject.name == "Summit") game.ReachSummit();
            if (c.gameObject.name == "Launch Pad") game.LaunchPlayer();
        }
    }
}



