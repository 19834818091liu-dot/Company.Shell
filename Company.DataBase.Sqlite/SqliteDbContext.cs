using Company.DataBase.Base.Models;
using SQLite.CodeFirst;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Company.DataBase.Sqlite
{
    public class SqliteDbContext:DbContext
    {
        public SqliteDbContext():base("SqliteDbContext")
        {
            
        }
        public DbSet<UserEntity> Users { get; set; }
        public DbSet<ElementEntity> Elements { get; set; }
        public DbSet<BomEntity> Boms { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            //定义创建Sqlite工具类
            var sqliteConnect = new SqliteCreateDatabaseIfNotExists<SqliteDbContext>(modelBuilder);
            //执行
            Database.SetInitializer(sqliteConnect);
        }
    }
}
