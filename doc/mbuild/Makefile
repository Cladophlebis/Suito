SRCDIR=../mdocs
DSTDIR=../docs
NKF=nkf.exe
PANDOC="C:/Program Files/Pandoc/pandoc.exe"


MDSRC=$(wildcard $(SRCDIR)/*.md)
MDDST=$(patsubst $(SRCDIR)/%.md,$(DSTDIR)/%.html,$(MDSRC))

IMGSRC=$(wildcard $(SRCDIR)/img/*)
IMGDST=$(patsubst $(SRCDIR)/%,$(DSTDIR)/%,$(IMGSRC))
CSSSRC=$(wildcard $(SRCDIR)/*.css)
CSSDST=$(patsubst $(SRCDIR)/%,$(DSTDIR)/%,$(CSSSRC))

all: \
	$(DSTDIR) $(DSTDIR)/img \
	$(MDDST) $(IMGDST) $(CSSDST)

$(DSTDIR):
	mkdir -p $(DSTDIR)

$(DSTDIR)/img:
	mkdir -p $(DSTDIR)/img

$(DSTDIR)/%.html :$(SRCDIR)/%.md
	$(PANDOC) -f markdown -t html -c base.css --mathjax --template=template.html $< >  $@

$(DSTDIR)/img/% : $(SRCDIR)/img/%
	cp -p $< $@

$(DSTDIR)/%.css : $(SRCDIR)/%.css
	cp -p $< $@
