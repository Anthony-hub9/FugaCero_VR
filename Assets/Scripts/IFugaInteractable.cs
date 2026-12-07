/// <summary>Objetos con los que el jugador puede interactuar (VR o teclado).</summary>
public interface IFugaInteractable
{
    string Prompt { get; }
    void Interact();
}
