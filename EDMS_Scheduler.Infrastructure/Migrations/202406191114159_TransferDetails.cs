namespace EDMS_Scheduler.Infrastructure.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class TransferDetails : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.TransferDetails",
                c => new
                    {
                        IdTransferDetails = c.Int(nullable: false, identity: true),
                        path = c.String(),
                        source = c.String(),
                        IdUser = c.Int(),
                        start = c.DateTime(),
                        end = c.DateTime(),
                        idStatus = c.Int(nullable: false),
                        TimeLine_idTimeLine = c.Int(),
                    })
                .PrimaryKey(t => t.IdTransferDetails)
                .ForeignKey("dbo.Stati", t => t.idStatus, cascadeDelete: true)
                .ForeignKey("dbo.Users", t => t.IdUser)
                .ForeignKey("dbo.Timelines", t => t.TimeLine_idTimeLine)
                .Index(t => t.IdUser)
                .Index(t => t.idStatus)
                .Index(t => t.TimeLine_idTimeLine);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.TransferDetails", "TimeLine_idTimeLine", "dbo.Timelines");
            DropForeignKey("dbo.TransferDetails", "IdUser", "dbo.Users");
            DropForeignKey("dbo.TransferDetails", "idStatus", "dbo.Stati");
            DropIndex("dbo.TransferDetails", new[] { "TimeLine_idTimeLine" });
            DropIndex("dbo.TransferDetails", new[] { "idStatus" });
            DropIndex("dbo.TransferDetails", new[] { "IdUser" });
            DropTable("dbo.TransferDetails");
        }
    }
}
