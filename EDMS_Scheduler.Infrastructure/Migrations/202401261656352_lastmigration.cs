namespace EDMS_Scheduler.Infrastructure.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class lastmigration : DbMigration
    {
        public override void Up()
        {
            DropForeignKey("dbo.Timelines", "idRisorsaTransfer", "dbo.Users");
            DropForeignKey("dbo.WoAttachments", "IdWo", "dbo.Timelines");
            DropIndex("dbo.Timelines", new[] { "idRisorsaTransfer" });
            DropIndex("dbo.WoAttachments", new[] { "IdWo" });
            DropColumn("dbo.Timelines", "DirfromHome");
            DropColumn("dbo.Timelines", "NoteFromResource");
            DropColumn("dbo.Timelines", "idRisorsaTransfer");
            DropColumn("dbo.Timelines", "filetransfertemplate");
            DropColumn("dbo.LogUploadPaymentLine", "RTI_T");
            DropColumn("dbo.LogUploadPaymentLine", "RTI");
            DropColumn("dbo.LogUploadPaymentLine", "Posted_T");
            DropColumn("dbo.LogUploadPaymentLine", "Posted");
            DropColumn("dbo.LogUploadPaymentLine", "PDD");
            DropTable("dbo.WoAttachments");
        }
        
        public override void Down()
        {
            CreateTable(
                "dbo.WoAttachments",
                c => new
                    {
                        IdAttachment = c.Int(nullable: false, identity: true),
                        IdWo = c.Int(nullable: false),
                        FileName = c.String(),
                        File = c.Binary(),
                        Description = c.String(),
                    })
                .PrimaryKey(t => t.IdAttachment);
            
            AddColumn("dbo.LogUploadPaymentLine", "PDD", c => c.DateTime(nullable: false));
            AddColumn("dbo.LogUploadPaymentLine", "Posted", c => c.String());
            AddColumn("dbo.LogUploadPaymentLine", "Posted_T", c => c.String());
            AddColumn("dbo.LogUploadPaymentLine", "RTI", c => c.String());
            AddColumn("dbo.LogUploadPaymentLine", "RTI_T", c => c.String());
            AddColumn("dbo.Timelines", "filetransfertemplate", c => c.String());
            AddColumn("dbo.Timelines", "idRisorsaTransfer", c => c.Int());
            AddColumn("dbo.Timelines", "NoteFromResource", c => c.String());
            AddColumn("dbo.Timelines", "DirfromHome", c => c.Boolean(nullable: false));
            CreateIndex("dbo.WoAttachments", "IdWo");
            CreateIndex("dbo.Timelines", "idRisorsaTransfer");
            AddForeignKey("dbo.WoAttachments", "IdWo", "dbo.Timelines", "idTimeLine", cascadeDelete: true);
            AddForeignKey("dbo.Timelines", "idRisorsaTransfer", "dbo.Users", "IdUtente");
        }
    }
}
