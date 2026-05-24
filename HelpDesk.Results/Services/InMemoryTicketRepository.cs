using HelpDesk.Results.Models;

namespace HelpDesk.Results.Services;

public sealed class InMemoryTicketRepository : ITicketRepository
{
    private readonly List<Ticket> _tickets =
    [
        new(1, "Printer does not print", "Open", 2, DateTime.UtcNow.AddDays(-4)),
        new(2, "VPN connection fails", "In progress", 1, DateTime.UtcNow.AddDays(-2)),
        new(3, "Need access to CRM", "Resolved", 3, DateTime.UtcNow.AddDays(-1))
    ];

    private int _nextId = 4;

    public IEnumerable<Ticket> GetAll()
    {
        lock (_tickets)
        {
            return _tickets.ToArray();
        }
    }

    public Ticket? GetById(int id)
    {
        lock (_tickets)
        {
            return _tickets.FirstOrDefault(ticket => ticket.Id == id);
        }
    }

    public Ticket Create(string title, int priority)
    {
        lock (_tickets)
        {
            var ticket = new Ticket(_nextId++, title.Trim(), "Open", priority, DateTime.UtcNow);
            _tickets.Add(ticket);

            return ticket;
        }
    }
}
