using Company.DataBase.Base.Models;
using Company.DataBase.Base.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.DataBase.Sqlite
{
    public class BomRepository :RepositoryBase, IBomRepository
    {
        public int Delete(BomEntity entity)
        {
            sqliteDbContext.Entry(entity).State = System.Data.Entity.EntityState.Deleted;
            return sqliteDbContext.SaveChanges();
        }

        public List<BomEntity> FindAll(string keyword)
        {
            return sqliteDbContext.Boms.Where(t => t.Model.Contains(keyword) || t.Name.Contains(keyword)).ToList();

        }

        public BomEntity Get(int id)
        {
            return sqliteDbContext.Boms.Find(id);
        }

        public List<BomEntity> GetAll()
        {
            return sqliteDbContext.Boms.ToList();
        }

        public int Insert(BomEntity entity)
        {
            sqliteDbContext.Entry(entity).State = System.Data.Entity.EntityState.Added;
            return sqliteDbContext.SaveChanges();
        }

        public int SaveChanged()
        {
            return sqliteDbContext.SaveChanges();
        }

        public BomEntity Select(string keyword)
        {
            return sqliteDbContext.Boms.ToList().Find(t =>t.Name == keyword);
        }

        public int UpDate(BomEntity entity)
        {
            sqliteDbContext.Entry(entity).State = System.Data.Entity.EntityState.Modified;
            return sqliteDbContext.SaveChanges();
        }
    }
}
