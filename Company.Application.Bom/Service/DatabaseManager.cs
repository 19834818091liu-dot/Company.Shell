using Company.Application.Share.Bom;
using Company.DataBase.Base.Models;
using Company.DataBase.Base.Repositories;
using ReactiveUI;
using ReactiveUI.Fody.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.Application.Bom.Service
{
    public class DatabaseManager :ReactiveObject, IDatabaseManager
    {
        [Reactive]
        public List<UserEntity> UserEntities { get; set; }
        [Reactive]
        public List<ElementEntity> ElementEntities { get; set; }
        [Reactive]
        public List<BomEntity> BomEntities { get; set; }
        public IUserRepository UserRepository { get; set; }

        public IElementRepository ElementRepository { get; set; }

        public IBomRepository BomRepository { get; set; }

        public DatabaseManager(IUserRepository userRepository,IElementRepository elementRepository,IBomRepository bomRepository)
        {
            UserRepository = userRepository;
            ElementRepository = elementRepository;
            BomRepository = bomRepository;
            GetAll();
        }
        public void GetAll()
        {
            UserEntities = UserRepository.GetAll();
            ElementEntities = ElementRepository.GetAll();
            BomEntities = BomRepository.GetAll();

            foreach (var entity in BomEntities)
            {
                var child = ElementEntities.FirstOrDefault(t => t.Model == entity.Model);
                entity.Child = child;
            }

        }

        public void Save()
        {
            UserRepository.SaveChanged();
            ElementRepository.SaveChanged();
            BomRepository.SaveChanged();
        }
    }
}
