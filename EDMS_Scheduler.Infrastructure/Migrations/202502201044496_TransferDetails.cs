namespace EDMS_Scheduler.Infrastructure.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class TransferDetails : DbMigration
    {
        public override void Up()
        {
            DropForeignKey("dbo.TransferDetails", "TimeLine_idTimeLine", "dbo.Timelines");
            DropIndex("dbo.TransferDetails", new[] { "TimeLine_idTimeLine" });
            RenameColumn(table: "dbo.TransferDetails", name: "TimeLine_idTimeLine", newName: "IdTimeLine");
            CreateTable(
                "dbo.TransferStatus",
                c => new
                    {
                        idStato = c.Int(nullable: false, identity: true),
                        Descrizione = c.String(),
                        Colore = c.String(),
                    })
                .PrimaryKey(t => t.idStato);
            
            AddColumn("dbo.TransferDetails", "Notes", c => c.String());
            AddColumn("dbo.TransferDetails", "OnnlySource", c => c.Boolean(nullable: false));
            AlterColumn("dbo.TransferDetails", "IdTimeLine", c => c.Int(nullable: false));
            CreateIndex("dbo.TransferDetails", "IdTimeLine");
            AddForeignKey("dbo.TransferDetails", "IdTimeLine", "dbo.Timelines", "idTimeLine", cascadeDelete: true);
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.TransferDetails", "IdTimeLine", "dbo.Timelines");
            DropIndex("dbo.TransferDetails", new[] { "IdTimeLine" });
            AlterColumn("dbo.TransferDetails", "IdTimeLine", c => c.Int());
            DropColumn("dbo.TransferDetails", "OnnlySource");
            DropColumn("dbo.TransferDetails", "Notes");
            DropTable("dbo.TransferStatus");
            RenameColumn(table: "dbo.TransferDetails", name: "IdTimeLine", newName: "TimeLine_idTimeLine");
            CreateIndex("dbo.TransferDetails", "TimeLine_idTimeLine");
            AddForeignKey("dbo.TransferDetails", "TimeLine_idTimeLine", "dbo.Timelines", "idTimeLine");
        }
    }
}
