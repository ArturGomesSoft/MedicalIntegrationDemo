using MedicalIntegrationDemo.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System;
using System.Collections.Generic;
using System.Text;

namespace MedicalIntegrationDemo.Data
{
    public sealed class MppsStatusValueConverter
        : ValueConverter<MppsStatus, string>
    {
        public MppsStatusValueConverter()
            : base(
                status => status == MppsStatus.InProgress
                    ? "IN PROGRESS"
                    : status == MppsStatus.Completed
                        ? "COMPLETED"
                        : "DISCONTINUED",

                value => value == "IN PROGRESS"
                    ? MppsStatus.InProgress
                    : value == "COMPLETED"
                        ? MppsStatus.Completed
                        : MppsStatus.Discontinued)
        {
        }
    }
}
