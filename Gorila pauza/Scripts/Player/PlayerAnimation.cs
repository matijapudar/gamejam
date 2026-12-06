using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Jedino mesto gde se postavljaju parametri Animatora za igraca.
///
/// Stanja: idle, barrel, climb. Bool parametri: hasBarrel, isClimbing.
/// Kod svakog frejma upisuje TACNE vrednosti, a Animator bira stanje:
///   hasBarrel == true                      -> barrel   (i dok se penje)
///   hasBarrel == false, isClimbing == true -> climb
///   oba false                              -> idle
///
/// Prelazi u Animatoru (Has Exit Time = OFF, Transition Duration = 0 za pixel art):
///   idle   -> barrel : hasBarrel == true
///   barrel -> idle   : hasBarrel == false  I  isClimbing == false
///   idle   -> climb  : isClimbing == true
///   climb  -> idle   : isClimbing == false I  hasBarrel == false
///   climb  -> barrel : hasBarrel == true
///   barrel -> climb  : hasBarrel == false  I  isClimbing == true
///
/// Opcioni parametri (postavljaju se samo ako postoje u Animatoru): speed (float), isGrounded (bool).
/// </summary>
public class PlayerAnimation : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] PlayerController controller;
    [SerializeField] PlayerCarry carry;

    [Header("Imena parametara (moraju da se poklope sa Animatorom)")]
    [SerializeField] string hasBarrelParam = "hasBarrel";
    [SerializeField] string isClimbingParam = "isClimbing";
    [SerializeField] string speedParam = "speed";
    [SerializeField] string groundedParam = "isGrounded";

    [Tooltip("Pauziraj climb animaciju kad igrac stoji na merdevinama i ne pritiska gore/dole.")]
    [SerializeField] bool pauseClimbWhenStill = true;

    int hHasBarrel, hIsClimbing, hSpeed, hGrounded;
    bool okHasBarrel, okIsClimbing, okSpeed, okGrounded;

    void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (controller == null) controller = GetComponentInParent<PlayerController>();
        if (carry == null) carry = GetComponentInParent<PlayerCarry>();

        hHasBarrel = Animator.StringToHash(hasBarrelParam);
        hIsClimbing = Animator.StringToHash(isClimbingParam);
        hSpeed = Animator.StringToHash(speedParam);
        hGrounded = Animator.StringToHash(groundedParam);

        var names = new HashSet<string>();
        if (animator != null && animator.runtimeAnimatorController != null)
            foreach (AnimatorControllerParameter p in animator.parameters) names.Add(p.name);

        okHasBarrel = names.Contains(hasBarrelParam);
        okIsClimbing = names.Contains(isClimbingParam);
        okSpeed = names.Contains(speedParam);
        okGrounded = names.Contains(groundedParam);

        if (animator != null && (!okHasBarrel || !okIsClimbing))
            Debug.LogWarning("PlayerAnimation: Animator nema parametre '" + hasBarrelParam + "' i/ili '" + isClimbingParam + "'.");
    }

    void Update()
    {
        if (animator == null || controller == null) return;

        bool hasBarrel = carry != null && carry.IsCarrying;
        bool climbing = controller.IsClimbing;

        if (okHasBarrel) animator.SetBool(hHasBarrel, hasBarrel);
        if (okIsClimbing) animator.SetBool(hIsClimbing, climbing);
        if (okSpeed) animator.SetFloat(hSpeed, Mathf.Abs(controller.MoveX));
        if (okGrounded) animator.SetBool(hGrounded, controller.IsGrounded);

        bool freeze = pauseClimbWhenStill && climbing && !hasBarrel && Mathf.Abs(controller.ClimbInput) < 0.1f;
        animator.speed = freeze ? 0f : 1f;
    }
}
