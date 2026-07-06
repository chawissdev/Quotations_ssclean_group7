using Application.Exceptions;
using Application.Features.QODT01.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QODT01.Query
{
    public class RevisionTemplate
    {
        public class Query : IRequest<QoMasterDetailDTO>
        {
            public Guid ArMasterId { get; set; }
        }

        public class Handler : IRequestHandler<Query, QoMasterDetailDTO>
        {
            private readonly ICleanDbContext _context;
            private readonly IMediator _mediator;
            private readonly ICurrentUserAccessor _user;

            public Handler(ICleanDbContext context, IMediator mediator, ICurrentUserAccessor user)
            {
                _context = context;
                _mediator = mediator;
                _user = user;
            }

            public async Task<QoMasterDetailDTO> Handle(Query request, CancellationToken cancellationToken)
            {
                var ar = await _context.Set<QoArMaster>()
                    .AsNoTracking()
                    .Where(x => x.OuCode == "1001" && x.ArMasterId == request.ArMasterId)
                    .Select(x => new { x.ArCode })
                    .FirstOrDefaultAsync(cancellationToken)
                    ?? throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01002");

                var source = await _context.Set<QoMaster>()
                    .AsNoTracking()
                    .Where(x => x.OuCode == "1001" && x.ArCode == ar.ArCode && x.Status == "A" && x.IsMaxRev)
                    .FirstOrDefaultAsync(cancellationToken);

                if (source == null)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01009");

                var maxRevNo = await _context.Set<QoMaster>()
                    .Where(x => x.OuCode == "1001" && x.QoNo == source.QoNo)
                    .MaxAsync(x => (int?)x.RevNo, cancellationToken) ?? source.RevNo;

                var dto = await _mediator.Send(new QoMasterDetail.Query { ArMasterId = request.ArMasterId }, cancellationToken);

                dto.QoId = null;
                dto.RevNo = maxRevNo + 1;
                dto.MaxRevNo = maxRevNo;
                dto.Status = "N";
                dto.StatusName = string.Equals(_user.Language, "EN", StringComparison.OrdinalIgnoreCase) ? "Normal" : "บันทึก";
                dto.RevisionRemark = null;
                dto.Items.ForEach(x => { x.QoDetId = null; x.RevisionFlag = false; });
                dto.Promotions.ForEach(x => { x.QoProId = null; x.RevisionFlag = false; });
                dto.Contents.ForEach(x => { x.QoContentId = null; x.RevisionFlag = false; });

                return dto;
            }
        }
    }
}
