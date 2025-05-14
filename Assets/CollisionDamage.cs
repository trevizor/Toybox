using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum DamageType
{
    SHOCK,
    HEAT,
    IMPACT
}

public class CollisionDamage : MonoBehaviour
{
    public DamageType damageType = DamageType.IMPACT;
    public float damageAmount = 10f;
    public float damageDelay = 1f;
    public float throwForce = 10f;
    private bool isOnDelay = true;
    public bool ignoreEnemies = false;
    public GameObject visualCue;

    public void Start()
    {
        Invoke(nameof(ResetDelay), damageDelay);
    }

    public void ResetDelay()
    {
        CancelInvoke(nameof(ResetDelay));
        isOnDelay = false;
    }


    public void DamageObject(Health targetHealth, ContactPoint point = new ContactPoint())
    {
        Vector3 throwDirection = point.normal;
        Vector3 throwPosition = point.point;
        if (throwPosition == Vector3.zero) throwPosition = transform.position;
        if (throwDirection == Vector3.zero) throwDirection = Vector3.up;
        targetHealth.Damage(damageAmount);
        isOnDelay = true;
        Rigidbody rb = targetHealth.gameObject.GetComponent<Rigidbody>();
        
        if (rb) rb.AddForce(throwDirection * -throwForce * rb.mass, ForceMode.VelocityChange);
        switch (damageType)
        {
            case DamageType.SHOCK:
                SoundManager.Instance.PlaySound("shock", throwPosition);
                //SoundManager.Instance.PlaySound("fence_1", throwPosition);
                break;
        }
        PlayerManager pm = targetHealth.gameObject.GetComponent<PlayerManager>();
        if (pm)
        {
            pm.pMovement.SetStun(0.5f);
            pm.pMovement.ThrowPlayer(throwPosition, throwForce);
        }

        Invoke(nameof(ResetDelay), damageDelay);
    }


    public void OnTriggerEnter(Collider other)
    {
        if (isOnDelay) return;
        if (ignoreEnemies && (other.gameObject.layer == LayerMask.NameToLayer("Creature") || other.gameObject.layer == LayerMask.NameToLayer("Enemy"))) return;
        Health targetHealth;
        targetHealth = other.gameObject.GetComponent<Health>();
        if (targetHealth == null) targetHealth = other.gameObject.GetComponentInParent<Health>();
        if (targetHealth == null) targetHealth = other.gameObject.GetComponentInChildren<Health>();
        if (targetHealth != null)
        {
            DamageObject(targetHealth);
        }
    }

    public void OnCollisionEnter(Collision collision)
    {
        if (isOnDelay) return;
        if (ignoreEnemies && (collision.gameObject.layer == LayerMask.NameToLayer("Creature") || collision.gameObject.layer == LayerMask.NameToLayer("Enemy"))) return;
        Health targetHealth;
        targetHealth = collision.collider.gameObject.GetComponent<Health>();
        ContactPoint point = collision.GetContact(0);
        if (targetHealth == null) targetHealth = collision.collider.gameObject.GetComponentInParent<Health>();
        if (targetHealth == null) targetHealth = collision.collider.gameObject.GetComponentInChildren<Health>();
        if(targetHealth != null)
        {
            DamageObject(targetHealth, point);
        }
    }

    public void DisableMe()
    {
        if (visualCue)
        {
            visualCue.SetActive(false);
        }
        Destroy(this);
    }
}
