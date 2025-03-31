all: clean publish

.PHONY: clean publish test

test:
	sudo dotnet test

publish:
	dotnet publish
	mv ./ipk-25-chat-src/bin/Release/net9.0/publish/* ./
	@mkdir -p ./Logging

clean:
	rm -rf ./ipk-25-chat
	rm -rf *.dll
	rm -rf ./*.json
	rm -rf ./*.pdb
	rm -rf ./ipk-25-chat-src/bin
	rm -rf ./ipk-25-chat-src/obj
