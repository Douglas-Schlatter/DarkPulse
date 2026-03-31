
#gu = git update vai colocar a msg junto
gu $target:
	git add .
	git commit -m"$target"
	git push