using Company.Application.Share.Bom;
using Company.Application.Share.Login;
using Company.Core.Enums;
using Company.Core.Extensions;
using Company.DataBase.Base.Models;
using ReactiveUI;
using ReactiveUI.Fody.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace Company.Application.Bom.ViewModels
{
    public class BomEntityViewModel:ReactiveObject
    {
        /// <summary>
        /// 当前的bom实体
        /// </summary>
        [Reactive]
        public BomEntity Current { get; set; } = new BomEntity();
        /// <summary>
        /// 料带宽度集合
        /// </summary>
        public List<TapeWidth> TapeWidths { get; set; } = EnumExtension.ToList<TapeWidth>();
        /// <summary>
        /// 当前选中的料带宽度
        /// </summary>
        [Reactive]
        public TapeWidth TapeWidth { get; set; } = TapeWidth._8mm;
        [Reactive]
        public ElementEntity ElementEntity { get; set; } = new ElementEntity();
        /// <summary>
        /// 运行模式集合
        /// </summary>
        public List<RunMode> RunModes { get; set; } = EnumExtension.ToList<RunMode>();
        /// <summary>
        /// 当前选中的运行模式
        /// </summary>
        public RunMode RunMode { get; set; } = RunMode.默认接料;
        public ICommand DeleteBomEntityCommand { get; set; }
        public ICommand AddBomEntityCommand { get; set; }
        public ICommand LoadedCommand { get; set; }
        public IDatabaseManager DatabaseManager { get; set; }
        public ISession Session { get; set; }

        public BomEntityViewModel(IDatabaseManager databaseManager,ISession session)
        {
            DatabaseManager = databaseManager;
            Session = session;
            DeleteBomEntityCommand = ReactiveCommand.Create<BomEntity>(OnDeleteBomEntityCommand);
            AddBomEntityCommand = ReactiveCommand.Create(OnAddBomEntityCommand);
            LoadedCommand = ReactiveCommand.Create(OnLoadedCommand);
        }

        private void OnLoadedCommand()
        {
            DatabaseManager.GetAll();
        }

        /// <summary>
        /// 添加物料
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void OnAddBomEntityCommand()
        {
            if(Current == null)
            {
                Session.MessageBox("插入数据不能为空");
                return;
            }
            if(string.IsNullOrEmpty(Current.Name))
            {
                Session.MessageBox("料号不能为空");
                return;
            }
            if(DatabaseManager.BomRepository.Select(Current.Name) != null)
            {
                Session.MessageBox($"{Current.Name}已经存在");
                return;
            }
            if(ElementEntity == null)
            {
                Session.MessageBox("请选择元件型号");
                return;
            }
            Current.TapeWidth = (int)TapeWidth;
            Current.RunMode = RunMode.ToString();
            Current.InsertDate = DateTime.Now;
            Current.Child = ElementEntity;
            Current.Model = ElementEntity.Model;
            //如果为元件测量和测量接料模式
            if(Current.RunMode == RunMode.元件测量.ToString() || Current.RunMode == RunMode.测量接料.ToString())
            {
                if(Current.Precision <= 0)
                {
                    Session.MessageBox("精度不能小于等于0");
                    return;
                }
                if(Current.StandardValue <= 0)
                {
                    Session.MessageBox("标称值不能小于等于0");
                    return;
                }
                Current.UpLimit = (Current.StandardValue * (Current.Precision + 100) / 100.0);   //上限
                Current.DownLimit = (Current.StandardValue * (100 - Current.Precision) / 100.0);  //下限
            }
            var count = DatabaseManager.BomRepository.Insert(Current);
            if (count > 0)
            {
                Session.MessageBox($"{Current.Name}添加成功");
                DatabaseManager.GetAll();
                Current = new BomEntity();
            }
            else
            {
                Session.MessageBox($"{Current.Name}添加失败");
            }
        }

        /// <summary>
        /// 删除bom
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void OnDeleteBomEntityCommand(BomEntity entity)
        {
            if(Session.MessageBox("是否执行删除操作",System.Windows.MessageBoxButton.OK))
            {
                DatabaseManager.BomRepository.Delete(entity);
                DatabaseManager.GetAll();
            }
        }
    }
}
