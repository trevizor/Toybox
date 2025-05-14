using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum CollisionStrength
{
    INSIGNIFICANT,
    MINIMUM,
    LIGHT,
    MEDIUM,
    HEAVY,
    EXTREME
}

public class FootCollisionCheck : MonoBehaviour
{
    public Health playerHealth;
    public float damagePerMS = 3f;
    public float minSpeedForDamage = 15f;
    public PlayerMovement movement;
    public PlayerManager pm;
    public Rigidbody rb;
    public Vector3 lastVelocity = Vector3.zero;
    public List<Vector3> previousVelocities;
    public List<float> lastImpactSum;
    public float previousVelocitiesSum;
    public int numPreviousVelocities = 60;
    public float lastStableHeight = 0f;
    public float lastStableTime = 0f;
    public float speedForStable = 0.1f;
    public float minFallHeightForDamage = 3f;
    public float maxSpeedSinceStable = 0f;
    // Start is called before the first frame update

    public void Start()
    {
        if(!pm) pm = GetComponent<PlayerManager>();
        if(!rb && pm) rb = pm.pRigidBody;
        previousVelocities = new List<Vector3>();
        lastImpactSum = new List<float>();
        for (int i = 0; i< numPreviousVelocities; i++)
        {
            previousVelocities.Add(Vector3.zero);
            lastImpactSum.Add(0);
        }
        previousVelocitiesSum = 0;
        UpdateStableHeight();
    }

    public void ResetAcumulatedImpact()
    {
        previousVelocities = new List<Vector3>();
        lastImpactSum = new List<float>();
        previousVelocitiesSum = 0;
        for (int i = 0; i < numPreviousVelocities; i++)
        {
            lastImpactSum.Add(0);
            previousVelocities.Add(Vector3.zero);
        }
    }

    public bool fallheightCheckDelay = false;
    public void FakeLateUpdate()
    {
        hasCheckedThisFrame = false;
        CheckFallHeight();
    }

    bool hasRunFixedUpdate = false;
    public bool prevWasOnGround = false;
    public bool wasOnGround = false;
    public void FixedUpdate()
    {
        hasRunFixedUpdate = true;
        if (pm.pMovement.isSliding) {
            prevWasOnGround = false;
            wasOnGround = false;
        }
        FakeLateUpdate();
        prevWasOnGround = wasOnGround;
        wasOnGround = pm.pMovement.isOnGround;
    }

    public void UpdateStableHeight ()
    {
        ResetAcumulatedImpact();
        lastStableTime = Time.time;
        lastStableHeight = rb.position.y;
        hasCheckedThisFrame = true;
        maxSpeedSinceStable = 0f;
    }
    bool hasCheckedThisFrame = false;
    void CheckFallHeight(bool isCollision = false)
    {
        if (!isCollision)
        {
            if (hasCheckedThisFrame) return;
            if (!hasRunFixedUpdate) return;
            if (fallheightCheckDelay) return;
        }
        if (!pm.hasInitializedControl) return;
        if (pm.isOnVehicle) {
            UpdateStableHeight();
            return;
        };
        hasCheckedThisFrame = true;
        float currentYpos = rb.position.y;
        float currentTime = Time.time;
        float falltime = (currentTime - lastStableTime);
        if (falltime <= 0.25f) return;
        if (currentYpos < lastStableHeight - 0.2f)
        {
            maxSpeedSinceStable = Mathf.Min(rb.linearVelocity.y, maxSpeedSinceStable);
            if (Mathf.Abs(rb.linearVelocity.y) <= speedForStable)
            {
                
                hasRunFixedUpdate = false;
                float medianSpeed = 0f;
                if (maxSpeedSinceStable < minSpeedForDamage) //< because it's lower than 0
                {
                    foreach (Vector3 sp in previousVelocities)
                    {
                        medianSpeed += sp.y;
                    }
                    medianSpeed = Mathf.Abs(medianSpeed / (previousVelocities.Count-1));
                }
                float fallSpeed = medianSpeed;
                //Debug.Log(fallHeight + " : " + falltime + " = " + fallSpeed);
                if (!pm.isUnderwater)
                {
                    if(prevWasOnGround || wasOnGround || pm.pMovement.isOnGround) NewDamageCalc(fallSpeed, isCollision);
                }
                if (prevWasOnGround && wasOnGround && pm.pMovement.isOnGround) UpdateStableHeight();
            }
            previousVelocities.Add(rb.linearVelocity);
            previousVelocities.RemoveAt(0);
        } else {
            hasRunFixedUpdate = false;
            UpdateStableHeight();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (pm.isOnVehicle) return;
        if(collision.GetContact(0).point.y < transform.position.y + 1f)
        {
            if(previousVelocities[previousVelocities.Count - 1].y < 0f)
            {
                if (pm.pRigidBody.linearVelocity.y > previousVelocities[previousVelocities.Count - 1].y)
                {
                    pm.pRigidBody.linearVelocity = new Vector3(pm.pRigidBody.linearVelocity.x, previousVelocities[previousVelocities.Count - 1].y, pm.pRigidBody.linearVelocity.z);
                }
            }
            hasCheckedThisFrame = false;
            pm.pMovement.CheckGroundForced();
            CheckFallHeight(true);
        }
    }

    public void ResetCheckDelay()
    {
        fallheightCheckDelay = false;
    }

    public void NewDamageCalc(float collisionImpact, bool isCollision)
    {
        //Debug.Log(collisionImpact + " is the impact");
        if (!isCollision)
        {
            if (pm.pMovement.isOnGround && (!wasOnGround && !prevWasOnGround)) isCollision = true;
        }
        CollisionStrength str = CollisionStrength.INSIGNIFICANT;
        if (collisionImpact > minSpeedForDamage * 0.5f) str = CollisionStrength.MINIMUM;
        if (collisionImpact > minSpeedForDamage * 0.75f) str = CollisionStrength.LIGHT;
        if (collisionImpact > minSpeedForDamage * 1f) str = CollisionStrength.MEDIUM;
        if (collisionImpact > minSpeedForDamage * 1.25f) str = CollisionStrength.HEAVY;
        if (collisionImpact > minSpeedForDamage * 2f) str = CollisionStrength.EXTREME;
        if (isCollision && str == CollisionStrength.INSIGNIFICANT) str = CollisionStrength.MINIMUM;
        //Debug.Log("Collision: " + collisionImpact.ToString() + " // " + str.ToString());
        if (str == CollisionStrength.INSIGNIFICANT) return;
        fallheightCheckDelay = true;
        Invoke(nameof(ResetCheckDelay), 0.5f);
        /*        if (Input.GetKey(KeyCode.LeftControl))
                {
                    Debug.Log("Current Impact:" + originalCollisionImpact);
                    Debug.Log("Impact dot: " + collisionNormalDot);
                    Debug.Log("Impact impulse Y: " + collision.impulse.y);
                    Debug.Log("Impulse magnitude: " + collision.impulse.magnitude);
                    Debug.Log("Impact Sum:" + collisionImpact);
                    Debug.Log("Median Velocity" + medianVelocity);
                }*/

        float targetDamage = Mathf.Max(collisionImpact - minSpeedForDamage/2f, 1f);
        pm.FPSController.UpdateLastStepPosition();
        //Debug.Log(str.ToString() + " // " + collisionImpact + " // dam: " + targetDamage);
        switch (str)
        {
            case CollisionStrength.MINIMUM:
                pm.PlayFootStep(true);
                //pm.pMovement.isOnGround = true;
                break;
            case CollisionStrength.LIGHT:
                //movement.SetStun(0.005f);
                if (isCollision)
                {
                    pm.FPSController.AddShakeAmount(0.025f);
                }
                pm.PlayFootStep(true);
                UpdateStableHeight();
                break;
            case CollisionStrength.MEDIUM:
                playerHealth.Damage(targetDamage * damagePerMS);
                SoundManager.Instance.PlaySound("fall_impact", pm.transform.position);
                movement.SetStun(0.4f);
                pm.FPSController.AddShakeAmount(0.05f);
                pm.PlayFootStep(true);
                UpdateStableHeight();
                break;
            case CollisionStrength.HEAVY:
                playerHealth.Damage(targetDamage * damagePerMS);
                SoundManager.Instance.PlaySound("fall_impact", pm.transform.position);
                movement.SetStun(0.6f);
                pm.FPSController.AddShakeAmount(0.075f);
                pm.PlayFootStep(true);
                UpdateStableHeight();
                break;
            case CollisionStrength.EXTREME:
                playerHealth.Damage(targetDamage * damagePerMS);
                SoundManager.Instance.PlaySound("fall_impact", pm.transform.position);
                movement.SetStun(1f);
                pm.FPSController.AddShakeAmount(0.1f);
                pm.PlayFootStep(true);
                UpdateStableHeight();
                break;
        }
    }


}
