using IDoc.Identity.Domain.Accounts;
using System;
using System.Collections.Generic;
using System.Text;

namespace IDoc.Identity.Security

{
    internal interface IPasswordVerifier

    {
        bool Verify(User user, string providedPassword);
    }
}
