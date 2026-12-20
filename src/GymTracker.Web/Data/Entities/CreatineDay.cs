namespace GymTracker.Web.Data.Entities;

/// <summary>
/// Risposta del giorno alla domanda "hai preso la creatina?".
/// Una riga per giorno al massimo: la data è la chiave. Nessuna riga = non ancora risposto.
/// </summary>
public class CreatineDay
{
    public DateOnly Date { get; set; }
    public bool Taken { get; set; }
}
