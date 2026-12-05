using CemacBourseCalc.Application.Presence.Dtos;
using MediatR;

namespace CemacBourseCalc.Application.Presence.Commands.SignalerPresence;

/// <summary>Un onglet ouvert sur le site dit « je suis là » (toutes les 60 s) et reçoit le compte du moment.</summary>
public sealed record SignalerPresenceCommand(Guid Visiteur) : IRequest<PresenceDto>;
