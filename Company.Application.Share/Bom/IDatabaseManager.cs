using Company.DataBase.Base.Models;
using Company.DataBase.Base.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.Application.Share.Bom
{
    public interface IDatabaseManager
    {
        List<UserEntity> UserEntities { get; }
        List<ElementEntity> ElementEntities { get; }
        List<BomEntity> BomEntities { get; }

        IUserRepository UserRepository { get; }
        IElementRepository ElementRepository { get; }
        IBomRepository BomRepository { get; }

        void Save();
        void GetAll();
    }
}
