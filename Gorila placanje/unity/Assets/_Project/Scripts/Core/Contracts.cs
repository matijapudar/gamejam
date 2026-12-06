using UnityEngine;

// UGOVOR izmedju Dev A i Dev B: interfejsi preko kojih skripte pricaju
// a da ne zavise jedna od druge direktno.

/// <summary>
/// Sve sto moze da primi stetu.
/// - PlayerStats (Dev A) ga implementira: bure i gorilino bure zovu TakeDamage na igracu.
/// - GorillaHealth (Dev B) ga implementira: ThrownBarrel zove TakeDamage na gorili (objekat mora imati tag "Boss").
/// </summary>
public interface IDamageable
{
    void TakeDamage(int amount);
}

/// <summary>
/// Bure koje igrac moze da uhvati. Implementira Barrel (Dev B).
/// PlayerCarry trazi kolajdere na "Barrel" layeru i proverava IsResting.
/// PickUp() treba da ukloni bure iz sveta (Destroy ili SetActive(false)).
/// </summary>
public interface IPickupBarrel
{
    bool IsResting { get; }
    void PickUp();
}

/// <summary>
/// Ucesnik u efektu zamene mesta. Implementiraju PlayerController (Dev A) i GorillaController (Dev B).
/// SwapEffect (Dev B) nadje igraca (tag "Player") i gorilu (tag "Boss") i pozove ove metode.
/// </summary>
public interface ISwapParticipant
{
    void EnterSwap(Vector3 position);
    void ExitSwap();
}
