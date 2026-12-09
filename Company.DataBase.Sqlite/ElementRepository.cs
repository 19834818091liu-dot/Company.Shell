using Company.DataBase.Base.Models;
using Company.DataBase.Base.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.DataBase.Sqlite
{
    public class ElementRepository :RepositoryBase, IElementRepository
    {
        public int Delete(ElementEntity entity)
        {
            sqliteDbContext.Entry(entity).State = System.Data.Entity.EntityState.Deleted;
            return sqliteDbContext.SaveChanges();
        }

        public List<ElementEntity> FindAll(string keyword)
        {
            return sqliteDbContext.Elements.Where(t => t.Model.Contains(keyword)).ToList();
        }

        public ElementEntity Get(int id)
        {
            return sqliteDbContext.Elements.Find(id);
        }

        public List<ElementEntity> GetAll()
        {
            return sqliteDbContext.Elements.ToList();
        }

        public int Insert(ElementEntity entity)
        {
            sqliteDbContext.Entry(entity).State = System.Data.Entity.EntityState.Added;
            return sqliteDbContext.SaveChanges();
        }
        public bool Exists(ElementEntity entity)
        {
            if (entity == null)
                return false;
            var list = sqliteDbContext.Elements.ToList();
            var temp = list.FirstOrDefault(t => t.Model == entity.Model);
            return temp != null;

        }
        public int SaveChanged()
        {
            return sqliteDbContext.SaveChanges();
        }

        public ElementEntity Select(string keyword)
        {
            return sqliteDbContext.Elements.ToList().Find(t => t.Model == keyword);
        }

        public int UpDate(ElementEntity entity)
        {
            sqliteDbContext.Entry(entity).State = System.Data.Entity.EntityState.Modified;
            return sqliteDbContext.SaveChanges();
        }
    }
}
