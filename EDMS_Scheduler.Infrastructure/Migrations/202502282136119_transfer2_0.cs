namespace EDMS_Scheduler.Infrastructure.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class transfer2_0 : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.TranfserDetailHistory",
                c => new
                    {
                        IdTranfserDetailHistory = c.Int(nullable: false, identity: true),
                        Date = c.DateTime(nullable: false),
                        Description = c.String(),
                        IdUser = c.Int(nullable: false),
                        IdTransferDetail = c.Int(nullable: false),
                    })
                .PrimaryKey(t => t.IdTranfserDetailHistory)
                .ForeignKey("dbo.TransferDetails", t => t.IdTransferDetail, cascadeDelete: true)
                .ForeignKey("dbo.Users", t => t.IdUser, cascadeDelete: true)
                .Index(t => t.IdUser)
                .Index(t => t.IdTransferDetail);
            
            AddColumn("dbo.TransferDetails", "TransferNots", c => c.String());
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.TranfserDetailHistory", "IdUser", "dbo.Users");
            DropForeignKey("dbo.TranfserDetailHistory", "IdTransferDetail", "dbo.TransferDetails");
            DropIndex("dbo.TranfserDetailHistory", new[] { "IdTransferDetail" });
            DropIndex("dbo.TranfserDetailHistory", new[] { "IdUser" });
            DropColumn("dbo.TransferDetails", "TransferNots");
            DropTable("dbo.TranfserDetailHistory");
        }
    }
}
