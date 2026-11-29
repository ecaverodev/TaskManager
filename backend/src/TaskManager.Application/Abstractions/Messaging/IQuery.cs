using MediatR;

namespace TaskManager.Application.Abstractions.Messaging;

public interface IQuery<out TResponse> : IRequest<TResponse>;
