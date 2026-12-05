using CemacBourseCalc.Application.Presence.Dtos;
using CemacBourseCalc.Application.Presence.Interfaces;
using MediatR;

namespace CemacBourseCalc.Application.Presence.Commands.SignalerPresence;

public sealed class SignalerPresenceCommandHandler(IRegistrePresence registre, TimeProvider horloge)
    : IRequestHandler<SignalerPresenceCommand, PresenceDto>
{
    public Task<PresenceDto> Handle(SignalerPresenceCommand c, CancellationToken cancellationToken) =>
        Task.FromResult(new PresenceDto(registre.Signaler(c.Visiteur, horloge.GetUtcNow())));
}
