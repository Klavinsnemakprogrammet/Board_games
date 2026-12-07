using System.Collections;
using UnityEngine;

public class EnemyScript : MonoBehaviour
{
    private static readonly int MedusaStateHash = Animator.StringToHash("Base Layer.Medusa");

    [SerializeField] private AnimationClip attackAnimation;
    [SerializeField] private AnimationClip dieAnimation;

    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private AnimatorOverrideController animationController;
    private AnimationClip idleAnimation;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        if (animator == null || animator.runtimeAnimatorController == null)
        {
            Debug.LogError("Medusa requires an Animator with a controller.", this);
            return;
        }

        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
        {
            if (clip.name == "Medusa")
            {
                idleAnimation = clip;
                break;
            }
        }

        if (idleAnimation == null || attackAnimation == null || dieAnimation == null)
        {
            Debug.LogError("Medusa idle, attack, and die animations must be assigned.", this);
            return;
        }

        animationController = new AnimatorOverrideController(animator.runtimeAnimatorController);
        animator.runtimeAnimatorController = animationController;
    }

    private void LateUpdate()
    {
        Camera sceneCamera = Camera.main;
        if (spriteRenderer != null && sceneCamera != null)
        {
            transform.rotation = sceneCamera.transform.rotation;
        }
    }

    public IEnumerator PlayAttackAnimation()
    {
        if (!PlayAnimation(attackAnimation))
        {
            yield break;
        }

        yield return new WaitForSeconds(attackAnimation.length);
        PlayAnimation(idleAnimation);
    }

    public IEnumerator PlayDieAnimation()
    {
        if (!PlayAnimation(dieAnimation))
        {
            yield break;
        }

        yield return new WaitForSeconds(dieAnimation.length);
    }

    public void Respawn()
    {
        PlayAnimation(idleAnimation);
    }

    private bool PlayAnimation(AnimationClip clip)
    {
        if (animationController == null || clip == null)
        {
            return false;
        }

        animationController[idleAnimation] = clip;
        animator.Play(MedusaStateHash, 0, 0f);
        animator.Update(0f);
        return true;
    }
}
