using System;

// VERSION PROVISOIRE — appartient à Dev C (borne et web).
// Créée par Dev A pour pouvoir tester le lutin : Dev C la remplace ou la complète.
// Contrat de la section 4 du brief, avec en plus une méthode Raise par événement :
// en C#, un événement statique ne peut être déclenché que depuis sa propre classe.
public static class GameEvents
{
    public static event Action<int, int> RoomEntered;   // (étage, salle) — B déclenche
    public static event Action<int, int> RoomCleared;   // tous les ennemis morts — B déclenche
    public static event Action<int> StarCollected;      // étage — B déclenche
    public static event Action<int> PlayerDied;         // index joueur — A déclenche
    public static event Action RunLost;                 // C décide (solo mort, ou 2 morts en duo)
    public static event Action RunWon;                  // B déclenche à la fin du dernier étage jouable
    public static event Action AnyInput;                // C écoute pour l'inactivité
    public static event Action RunStarted;              // une partie commence (écran titre quitté) — C remet le chrono à zéro

    public static void RaiseRoomEntered(int floor, int room) => RoomEntered?.Invoke(floor, room);
    public static void RaiseRoomCleared(int floor, int room) => RoomCleared?.Invoke(floor, room);
    public static void RaiseStarCollected(int floor) => StarCollected?.Invoke(floor);
    public static void RaisePlayerDied(int playerIndex) => PlayerDied?.Invoke(playerIndex);
    public static void RaiseRunLost() => RunLost?.Invoke();
    public static void RaiseRunWon() => RunWon?.Invoke();
    public static void RaiseAnyInput() => AnyInput?.Invoke();
    public static void RaiseRunStarted() => RunStarted?.Invoke();
}
