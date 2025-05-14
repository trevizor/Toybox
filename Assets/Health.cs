using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;

public class Health : MonoBehaviour
{

    public float maxHealth = 100f;
    [HideInInspector]
    public float minHealth = 25;
    [HideInInspector]
    private float healthRegenOnRest = 50;
    public float currentHealth;

    private bool damageCoolDown = false;
    private float damageCoolDownTime = 0.1f;

    public PlayerManager player;
    public Creature creature;
    private CollisionDamage damageCollider;
    public bool ignoreRadiation = false;
    // Use this for initialization
    void Start()
    {
        //what was this???
        //if (currentHealth != 0) maxHealth = currentHealth;
        currentHealth = maxHealth;
        player = GetComponent<PlayerManager>();
        creature = GetComponent<Creature>();
        if(creature == null) creature = GetComponentInParent<Creature>();
        damageCollider = GetComponent<CollisionDamage>();
    }

    public bool Heal(float amount)
    {
        if(currentHealth < maxHealth)
        {
            currentHealth += amount;
            if (currentHealth > maxHealth)
            {
                currentHealth = maxHealth;
            }
            if (player != null)
            {
                player.SetHealthFX(currentHealth);
            }
            return true;
        }
        return false;
        
    }

    public void RestRegen()
    {
        float targetHeal = healthRegenOnRest;
        if (player.isIndoors)
        {
            targetHeal += 20f;
        }
        if (currentHealth < targetHeal)
        {
            currentHealth = targetHeal;
            player.SetHealthFX(currentHealth);
        }
    }

    public void TimeRegen()
    {
        if (currentHealth < minHealth)
        {
            currentHealth++;
            Invoke(nameof(TimeRegen), 5f);
            if(player != null)
            {
                player.SetHealthFX(currentHealth);
            }
        }
    }

    public void SetMaxHealth(float _value)
    {
        maxHealth = _value;
        if (currentHealth > maxHealth) currentHealth = maxHealth;
    }

    public void ResetDamageCoolDown()
    {
        damageCoolDown = false;
    }

    bool hasTriggeredDialog = false;

    public void Damage(float _value, Creature _creature)
    {
        Damage(_value);
        /*if (creature)
        {
            if(creature.speciesId != _creature.speciesId) //prevents friendly fire between carnivores
            {
                Damage(_value);
                if (creature.ownCreatureType == CreatureType.PREDATOR)
                {
                    creature.TriggerHunt(_creature.gameObject, true);
                }
            }
        } else
        {
            Damage(_value);
        }*/
    }

    public void DialogTriggerWrapper()
    {
        player.dialogManager.StartForcedDialog("tut_low_health");
    }

    public void Damage(float _value)
    {
        if (_value <= 0) return;
        if (player && damageCoolDown) return;
        if (player)
        {
            damageCoolDown = true;
            if (SaveManager.Instance.tempDisableSave) return;
            Invoke(nameof(ResetDamageCoolDown), damageCoolDownTime);
        }
        currentHealth -= _value;
        if (currentHealth <= 0)
        {
            Dead();
            Destroy(this, 0.1f);
            return;
        } else
        {
            if (player != null)
            {
                player.DamageFeedback(_value);
                if (hasTriggeredDialog) return;
                if (currentHealth <= 40)
                {
                    hasTriggeredDialog = true;
                    if (!SaveManager.Instance.HasPastDialog("tut_low_health"))
                    {
                        Invoke(nameof(DialogTriggerWrapper), 15f);
                    }

                }
            }
        }

        if (currentHealth < minHealth)
        {
            Invoke(nameof(TimeRegen), 5f);
        }
    }
    public void Damage(float _value, Vector3 origin)
    {
        currentHealth -= _value;
        if (player != null)
        {
            player.DamageFeedback(_value / maxHealth);
        }
        if (currentHealth <= 0)
        {
            Dead();
        }
        if (currentHealth < minHealth)
        {
            Invoke(nameof(TimeRegen), 5f);
        }
    }

    public void Recover(float _value)
    {
        currentHealth += _value;
        if (currentHealth > maxHealth)
        {
            currentHealth = maxHealth;
        }
    }

    public void Dead(float _delay = 0)
    {
        CancelInvoke();

        if (damageCollider)
        {
            damageCollider.DisableMe();
        }
        //TODO: make cool things before things die
        if(gameObject == GameManager.Instance.player.gameObject)
        {
            PlayerManager playerComp = GameManager.Instance.player;
            if (playerComp != null) {
                playerComp.Die();
            }
            return;
        }
    }
}
