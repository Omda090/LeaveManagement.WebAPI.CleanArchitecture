using FluentValidation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static LeaveMgmt.Application.DTOs.DTOs;

namespace LeaveMgmt.Application.Validation
{
    public class CreateLeaveRequestValidator : AbstractValidator<CreateLeaveRequestDto>
    {
        public CreateLeaveRequestValidator()
        {
            RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
            RuleFor(x => x.StartDate).LessThanOrEqualTo(x => x.EndDate);
        }
    }
}
