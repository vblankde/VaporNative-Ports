SHELL := /bin/bash

.DEFAULT_GOAL := help
.PHONY: help player test pack verify clean

help: ## Show this help
	@grep -E '^[a-z%-]+:.*## ' $(MAKEFILE_LIST) | awk 'BEGIN {FS = ":.*## "}; {printf "  %-10s %s\n", $$1, $$2}'

player: ## Download Unity's Android player module, once
	@bash scripts/fetch-unity.sh

test: player ## Run every test
	@bash scripts/test.sh

pack: ## Pack every port and the list of them
	@python3 scripts/pack.py build

verify: test pack ## Run every test, then pack the ports

clean: ## Remove build output
	rm -rf build
	find . -type d \( -name bin -o -name obj -o -name __pycache__ \) -prune -exec rm -rf {} +
