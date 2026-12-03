using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace DocumentApproval.Application.Interfaces;

public interface IMessagePublisher
{
    Task PublishAsync(
        Guid messageId,
        string payload,
        string correlationId,
        CancellationToken cancellationToken = default);
}
